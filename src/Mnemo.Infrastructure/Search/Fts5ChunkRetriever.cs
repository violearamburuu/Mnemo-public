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

    // bm25() is negative and lower is better, so the lowest sum is the note that matches most, and most strongly.
    // bm25() only works in the full-text query itself, so the matches are MATERIALIZED before grouping
    // (otherwise SQLite flattens the CTE into the GROUP BY and refuses the call).
    private const string NoteSearchSql = """
        WITH Hits AS MATERIALIZED (
            SELECT rowid AS ChunkId, bm25(ChunksFts, 3.0, 1.0, 0.0) AS Score
            FROM ChunksFts
            WHERE ChunksFts MATCH {0} AND subject_id = {1}
        )
        SELECT c.NoteId AS Value
        FROM Hits
        JOIN Chunks AS c ON c.Id = Hits.ChunkId
        GROUP BY c.NoteId
        ORDER BY SUM(Hits.Score)
        LIMIT {2}
        """;

    public async Task<IReadOnlyList<NoteOutline>> FindOutlinesAsync(
        int subjectId, string question, int limit = IChunkRetriever.DefaultOutlineLimit, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(limit);
        var query = SpanishQueryBuilder.Build(question);
        if (query is null)
        {
            return [];
        }

        var noteIds = await context.Database
            .SqlQueryRaw<int>(NoteSearchSql, query, subjectId, limit)
            .ToListAsync(cancellationToken);
        if (noteIds.Count == 0)
        {
            return [];
        }

        var rows = await context.Chunks
            .Where(chunk => noteIds.Contains(chunk.NoteId))
            .OrderBy(chunk => chunk.Order)
            .Select(chunk => new { chunk.Id, chunk.NoteId, chunk.Note!.SubjectId, chunk.Note.Title, chunk.HeadingPath })
            .ToListAsync(cancellationToken);

        return noteIds
            .Select(noteId => rows.Where(row => row.NoteId == noteId).ToList())
            .Where(noteRows => noteRows.Count > 0)
            .Select(noteRows => new NoteOutline(
                noteRows[0].NoteId,
                noteRows[0].SubjectId,
                noteRows[0].Id,
                noteRows[0].Title,
                noteRows
                    // Notes whose first "#" heading is the title have it at the start of every path: skip it.
                    .Select(row => row.HeadingPath.Segments.SkipWhile(segment => segment == row.Title).FirstOrDefault())
                    .OfType<string>()
                    .Distinct()
                    .ToList()))
            .ToList();
    }
}
