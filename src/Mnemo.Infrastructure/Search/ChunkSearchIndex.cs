using Microsoft.EntityFrameworkCore;
using Mnemo.Infrastructure.Persistence;

namespace Mnemo.Infrastructure.Search;

/// <summary>
/// Keeps the FTS5 table ChunksFts in step with the Chunks table (rowid = chunk id).
/// The "heading" column holds the note title plus the heading path, so both are searchable.
/// </summary>
public static class ChunkSearchIndex
{
    /// <summary>
    /// Removes index rows for chunks that were replaced or deleted. Needed explicitly because
    /// SQLite can reuse the id of a deleted chunk for a new one.
    /// </summary>
    public static async Task RemoveAsync(MnemoDbContext context, IReadOnlyCollection<int> chunkIds, CancellationToken cancellationToken)
    {
        if (chunkIds.Count == 0)
        {
            return;
        }

        // Ids are integers from our own database, so joining them into the SQL is safe.
        var sql = "DELETE FROM ChunksFts WHERE rowid IN (" + string.Join(",", chunkIds) + ")";
        await context.Database.ExecuteSqlRawAsync(sql, cancellationToken);
    }

    /// <summary>Indexes chunks that aren't indexed yet and drops rows whose chunk no longer exists.</summary>
    public static async Task SynchronizeAsync(MnemoDbContext context, CancellationToken cancellationToken)
    {
        await context.Database.ExecuteSqlRawAsync(
            "DELETE FROM ChunksFts WHERE rowid NOT IN (SELECT Id FROM Chunks)", cancellationToken);

        await context.Database.ExecuteSqlRawAsync("""
            INSERT INTO ChunksFts (rowid, heading, text, subject_id)
            SELECT c.Id,
                   CASE WHEN c.HeadingPath = '' THEN n.Title ELSE n.Title || ' › ' || c.HeadingPath END,
                   c.Text,
                   n.SubjectId
            FROM Chunks c
            JOIN Notes n ON n.Id = c.NoteId
            WHERE c.Id NOT IN (SELECT rowid FROM ChunksFts)
            """, cancellationToken);
    }
}
