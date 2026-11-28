using Microsoft.EntityFrameworkCore;
using Mnemo.Application.Browsing;
using Mnemo.Infrastructure.Persistence;

namespace Mnemo.Infrastructure.Search;

public sealed class EfNotesCatalog(MnemoDbContext context) : INotesCatalog
{
    public async Task<IReadOnlyList<SubjectSummary>> GetSubjectsAsync(CancellationToken cancellationToken = default)
    {
        var subjects = await context.Subjects
            .Where(subject => subject.Notes.Any())
            .Select(subject => new SubjectSummary(subject.Id, subject.Name, subject.Notes.Count))
            .ToListAsync(cancellationToken);
        // Sorted in memory: SQLite's ORDER BY doesn't know Spanish accents.
        return subjects.OrderBy(subject => subject.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    public async Task<SubjectDetails?> GetSubjectAsync(int subjectId, CancellationToken cancellationToken = default)
    {
        var subject = await context.Subjects
            .Where(s => s.Id == subjectId)
            .Select(s => new { s.Id, s.Name })
            .SingleOrDefaultAsync(cancellationToken);
        if (subject is null)
        {
            return null;
        }

        var notes = await context.Notes
            .Where(note => note.SubjectId == subjectId)
            .Select(note => new NoteSummary(note.Id, note.Title, note.Chunks.Count))
            .ToListAsync(cancellationToken);
        return new SubjectDetails(subject.Id, subject.Name,
            notes.OrderBy(note => note.Title, StringComparer.CurrentCultureIgnoreCase).ToList());
    }

    public async Task<NoteDetails?> GetNoteAsync(int noteId, CancellationToken cancellationToken = default)
    {
        var note = await context.Notes
            .Where(n => n.Id == noteId)
            .Select(n => new { n.Id, n.SubjectId, SubjectName = n.Subject!.Name, n.Title })
            .SingleOrDefaultAsync(cancellationToken);
        if (note is null)
        {
            return null;
        }

        var chunks = await context.Chunks
            .Where(chunk => chunk.NoteId == noteId)
            .OrderBy(chunk => chunk.Order)
            .Select(chunk => new ChunkView(chunk.Id, chunk.HeadingPath, chunk.Text))
            .ToListAsync(cancellationToken);
        return new NoteDetails(note.Id, note.SubjectId, note.SubjectName, note.Title, chunks);
    }

    public Task<string?> GetNotePathAsync(int noteId, CancellationToken cancellationToken = default) =>
        context.Notes
            .Where(note => note.Id == noteId)
            .Select(note => note.RelativePath)
            .SingleOrDefaultAsync(cancellationToken);
}
