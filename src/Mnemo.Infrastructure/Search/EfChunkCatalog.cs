using Microsoft.EntityFrameworkCore;
using Mnemo.Application.Retrieval;
using Mnemo.Infrastructure.Persistence;

namespace Mnemo.Infrastructure.Search;

public sealed class EfChunkCatalog(MnemoDbContext context) : IChunkCatalog
{
    public async Task<IReadOnlyList<RetrievedChunk>> GetChunksAsync(
        int subjectId, int? noteId = null, CancellationToken cancellationToken = default)
    {
        // Filtering on the note's subject too means a note id from another subject returns nothing.
        var query = context.Chunks.Where(chunk => chunk.Note!.SubjectId == subjectId);
        if (noteId is not null)
        {
            query = query.Where(chunk => chunk.NoteId == noteId);
        }

        return await query
            .OrderBy(chunk => chunk.Note!.Title)
            .ThenBy(chunk => chunk.NoteId)
            .ThenBy(chunk => chunk.Order)
            .Select(chunk => new RetrievedChunk(
                chunk.Id, chunk.NoteId, chunk.Note!.SubjectId, chunk.Note.Title, chunk.HeadingPath, chunk.Text))
            .ToListAsync(cancellationToken);
    }
}
