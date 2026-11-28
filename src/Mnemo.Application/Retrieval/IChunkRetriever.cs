namespace Mnemo.Application.Retrieval;

/// <summary>
/// Finds the chunks most relevant to a question. Always scoped to one subject: subjects never mix.
/// Full-text search today; an embeddings-based implementation can be added behind the same interface.
/// </summary>
public interface IChunkRetriever
{
    public const int DefaultLimit = 6;

    /// <returns>Best match first; empty when nothing in the subject matches.</returns>
    Task<IReadOnlyList<RetrievedChunk>> SearchAsync(
        int subjectId, string question, int limit = DefaultLimit, CancellationToken cancellationToken = default);
}
