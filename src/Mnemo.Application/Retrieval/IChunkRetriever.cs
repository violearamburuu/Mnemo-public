namespace Mnemo.Application.Retrieval;

/// <summary>
/// Finds the chunks most relevant to a question. Always scoped to one subject: subjects never mix.
/// Full-text search today; an embeddings-based implementation can be added behind the same interface.
/// </summary>
public interface IChunkRetriever
{
    public const int DefaultLimit = 6;
    public const int DefaultOutlineLimit = 3;

    /// <returns>Best match first; empty when nothing in the subject matches.</returns>
    Task<IReadOnlyList<RetrievedChunk>> SearchAsync(
        int subjectId, string question, int limit = DefaultLimit, CancellationToken cancellationToken = default);

    /// <summary>
    /// The notes that match the question best overall (summing the matches of all their sections), each with
    /// its list of top-level topics. Lets a broad question ("¿qué patrones vimos?") see every topic of a note,
    /// not only the few sections that fit in <see cref="SearchAsync"/>.
    /// </summary>
    /// <returns>Best note first; empty when nothing in the subject matches.</returns>
    Task<IReadOnlyList<NoteOutline>> FindOutlinesAsync(
        int subjectId, string question, int limit = DefaultOutlineLimit, CancellationToken cancellationToken = default);
}

/// <param name="FirstChunkId">Where a citation of the outline links to (the top of the note).</param>
/// <param name="Topics">The note's top-level headings, in reading order.</param>
public sealed record NoteOutline(int NoteId, int SubjectId, int FirstChunkId, string NoteTitle, IReadOnlyList<string> Topics);
