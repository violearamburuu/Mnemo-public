using Microsoft.EntityFrameworkCore;
using Mnemo.Application.Retrieval;
using Mnemo.Infrastructure.Persistence;

namespace Mnemo.Infrastructure.Search;

/// <summary>BM25 full-text search over ChunksFts, filtered to one subject inside the query.</summary>
public sealed class Fts5ChunkRetriever(MnemoDbContext context) : IChunkRetriever
{
    // bm25() column weights, in table order: heading (title + heading path), text, subject_id.
    // A match in a heading says more about what the chunk is about than one in the body.
    private const string SearchSql = """
        SELECT rowid AS Value
        FROM ChunksFts
        WHERE ChunksFts MATCH {0} AND subject_id = {1}
        ORDER BY bm25(ChunksFts, 3.0, 1.0, 0.0)
        LIMIT {2}
        """;

    public async Task<IReadOnlyList<RetrievedChunk>> SearchAsync(
        int subjectId, string question, int limit = IChunkRetriever.DefaultLimit, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(limit);
        var query = SpanishQueryBuilder.Build(question);
        if (query is null)
        {
            return [];
        }

        var rankedIds = await context.Database
            .SqlQueryRaw<int>(SearchSql, query, subjectId, limit)
            .ToListAsync(cancellationToken);
        if (rankedIds.Count == 0)
        {
            return [];
        }

        var chunks = await context.Chunks
            .Where(chunk => rankedIds.Contains(chunk.Id))
            .Select(chunk => new RetrievedChunk(
                chunk.Id, chunk.NoteId, chunk.Note!.SubjectId, chunk.Note.Title, chunk.HeadingPath, chunk.Text))
            .ToListAsync(cancellationToken);

        var rankById = rankedIds.Select((id, rank) => (id, rank)).ToDictionary(pair => pair.id, pair => pair.rank);
        return chunks.OrderBy(chunk => rankById[chunk.ChunkId]).ToList();
    }
}
