using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Mnemo.Application.Importing;
using Mnemo.Domain.Notes;
using Mnemo.Domain.Subjects;
using Mnemo.Infrastructure.Persistence;
using Mnemo.Infrastructure.Search;

namespace Mnemo.Infrastructure.Importing;

/// <summary>
/// Imports a Notion Markdown export: each top-level folder is a subject, each .md file a note.
/// Runs in one transaction, so the notes, chunks and search index never disagree.
/// </summary>
public sealed class NotesImporter(
    MnemoDbContext context,
    MarkdownChunker chunker,
    TimeProvider timeProvider,
    ILogger<NotesImporter> logger) : INotesImporter
{
    private const string MarkdownPattern = "*.md";

    public async Task<ImportReport> ImportAsync(string notesDirectory, CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(notesDirectory))
        {
            throw new DirectoryNotFoundException($"Notes folder not found: {notesDirectory}");
        }

        var failedFiles = new List<string>();
        var files = ReadNoteFiles(notesDirectory, failedFiles);

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var subjects = await context.Subjects.ToDictionaryAsync(subject => subject.FolderName, StringComparer.Ordinal, cancellationToken);
        var existingNotes = await context.Notes
            .Include(note => note.Chunks)
            .ToDictionaryAsync(note => note.RelativePath, StringComparer.Ordinal, cancellationToken);

        var now = timeProvider.GetUtcNow();
        var staleChunkIds = new List<int>();
        var seenPaths = new HashSet<string>(failedFiles, StringComparer.Ordinal); // a file we couldn't read is not deleted
        int added = 0, updated = 0, unchanged = 0;

        foreach (var file in files)
        {
            seenPaths.Add(file.RelativePath);
            var hash = file.ComputeHash();

            if (existingNotes.TryGetValue(file.RelativePath, out var existing))
            {
                if (existing.ContentHash == hash)
                {
                    unchanged++;
                    continue;
                }

                staleChunkIds.AddRange(existing.Chunks.Select(chunk => chunk.Id));
                var changed = chunker.Split(file.Content, file.FallbackTitle);
                existing.ReplaceContent(changed.Title, hash, changed.Chunks, now);
                updated++;
                continue;
            }

            var subject = await GetOrCreateSubjectAsync(subjects, file.SubjectFolder, cancellationToken);
            var chunked = chunker.Split(file.Content, file.FallbackTitle);
            var note = new Note(subject.Id, chunked.Title, file.RelativePath, hash, now);
            note.ReplaceContent(chunked.Title, hash, chunked.Chunks, now);
            context.Notes.Add(note);
            added++;
        }

        var removedNotes = existingNotes.Values.Where(note => !seenPaths.Contains(note.RelativePath)).ToList();
        foreach (var note in removedNotes)
        {
            staleChunkIds.AddRange(note.Chunks.Select(chunk => chunk.Id));
            context.Notes.Remove(note);
        }

        await context.SaveChangesAsync(cancellationToken);
        await RemoveEmptySubjectsAsync(cancellationToken);
        await ChunkSearchIndex.RemoveAsync(context, staleChunkIds, cancellationToken);
        await ChunkSearchIndex.SynchronizeAsync(context, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var report = new ImportReport(added, updated, unchanged, removedNotes.Count,
            await context.Subjects.CountAsync(cancellationToken), failedFiles);
        logger.LogInformation("Imported notes from {NotesDirectory}: {Report}", notesDirectory, report);
        return report;
    }

    private List<NoteFile> ReadNoteFiles(string notesDirectory, List<string> failedFiles)
    {
        var files = new List<NoteFile>();
        var paths = Directory.EnumerateFiles(notesDirectory, MarkdownPattern, SearchOption.AllDirectories)
            .Where(path => !IsHidden(Path.GetRelativePath(notesDirectory, path)))
            .Order(StringComparer.Ordinal);

        foreach (var path in paths)
        {
            try
            {
                files.Add(NoteFile.Read(notesDirectory, path));
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                var relativePath = Path.GetRelativePath(notesDirectory, path).Replace('\\', '/');
                logger.LogWarning(exception, "Could not read note {Path}", relativePath);
                failedFiles.Add(relativePath);
            }
        }

        return files;
    }

    // Hidden files and folders are skipped: the upload page stages files in ".uploads" before moving them in.
    private static bool IsHidden(string relativePath) =>
        relativePath.Split('/', '\\').Any(segment => segment.StartsWith('.'));

    private async Task<Subject> GetOrCreateSubjectAsync(
        Dictionary<string, Subject> subjects, string folderName, CancellationToken cancellationToken)
    {
        if (subjects.TryGetValue(folderName, out var subject))
        {
            return subject;
        }

        subject = new Subject(NotionName.Clean(folderName), folderName);
        context.Subjects.Add(subject);
        await context.SaveChangesAsync(cancellationToken); // the new subject's id is needed by its notes
        subjects.Add(folderName, subject);
        return subject;
    }

    /// <summary>Removes subjects left without notes, unless they have exam history worth keeping.</summary>
    private async Task RemoveEmptySubjectsAsync(CancellationToken cancellationToken)
    {
        var emptySubjects = await context.Subjects
            .Where(subject => !subject.Notes.Any())
            .Where(subject => !context.ExamAttempts.Any(attempt => attempt.SubjectId == subject.Id))
            .ToListAsync(cancellationToken);

        if (emptySubjects.Count == 0)
        {
            return;
        }

        context.Subjects.RemoveRange(emptySubjects);
        await context.SaveChangesAsync(cancellationToken);
    }
}
