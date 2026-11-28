using Mnemo.Domain.Notes;

namespace Mnemo.Application.Browsing;

/// <summary>Read-only views of subjects, notes and chunks for the UI.</summary>
public interface INotesCatalog
{
    /// <returns>Subjects that have at least one note, by name.</returns>
    Task<IReadOnlyList<SubjectSummary>> GetSubjectsAsync(CancellationToken cancellationToken = default);

    /// <returns>Null when the subject doesn't exist.</returns>
    Task<SubjectDetails?> GetSubjectAsync(int subjectId, CancellationToken cancellationToken = default);

    /// <returns>Null when the note doesn't exist.</returns>
    Task<NoteDetails?> GetNoteAsync(int noteId, CancellationToken cancellationToken = default);

    /// <returns>The note's path inside the notes folder (e.g. "Redes/Capas/Capas.md"); null when it doesn't exist.</returns>
    Task<string?> GetNotePathAsync(int noteId, CancellationToken cancellationToken = default);
}

public sealed record SubjectSummary(int Id, string Name, int NoteCount);

public sealed record SubjectDetails(int Id, string Name, IReadOnlyList<NoteSummary> Notes);

public sealed record NoteSummary(int Id, string Title, int ChunkCount);

public sealed record NoteDetails(int Id, int SubjectId, string SubjectName, string Title, IReadOnlyList<ChunkView> Chunks);

public sealed record ChunkView(int Id, HeadingPath HeadingPath, string Text);
