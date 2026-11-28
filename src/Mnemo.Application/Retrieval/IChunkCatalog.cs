namespace Mnemo.Application.Retrieval;

/// <summary>Lists the chunks of a subject (or of one of its notes), e.g. to build an exam.</summary>
public interface IChunkCatalog
{
    /// <param name="noteId">Only this note's chunks; ignored unless the note belongs to <paramref name="subjectId"/>.</param>
    /// <returns>Chunks in note and reading order; empty when the subject (or note) has none.</returns>
    Task<IReadOnlyList<RetrievedChunk>> GetChunksAsync(int subjectId, int? noteId = null, CancellationToken cancellationToken = default);
}
