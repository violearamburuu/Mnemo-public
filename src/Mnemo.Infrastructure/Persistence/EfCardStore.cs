using Microsoft.EntityFrameworkCore;
using Mnemo.Application.Cards;
using Mnemo.Domain.Cards;

namespace Mnemo.Infrastructure.Persistence;

public sealed class EfCardStore(MnemoDbContext context) : ICardStore
{
    public async Task<IReadOnlyList<DeckCard>> GetDeckAsync(int subjectId, int? noteId = null, CancellationToken cancellationToken = default)
    {
        var cards = context.Cards.AsNoTracking().Where(card => card.SubjectId == subjectId);
        if (noteId is not null)
        {
            cards = cards.Where(card => card.SourceNoteId == noteId);
        }

        var rows = await cards
            .Select(card => new
            {
                Card = card,
                ReviewCount = context.CardReviews.Count(review => review.CardId == card.Id),
                Last = context.CardReviews
                    .Where(review => review.CardId == card.Id)
                    .OrderByDescending(review => review.ReviewedAt)
                    .ThenByDescending(review => review.Id)
                    .FirstOrDefault(),
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new DeckCard(
                row.Card.Id, row.Card.Front, row.Card.Back, row.Card.SourceNoteId, row.Card.SourceChunkId,
                row.Card.SourceNoteTitle, row.Card.SourceHeading,
                row.Last?.Rating, row.Last?.ReviewedAt, row.ReviewCount))
            .ToList();
    }

    public async Task<IReadOnlyDictionary<int, IReadOnlyList<string>>> GetFrontsByChunkAsync(
        int subjectId, CancellationToken cancellationToken = default)
    {
        var rows = await context.Cards.AsNoTracking()
            .Where(card => card.SubjectId == subjectId && card.SourceChunkId != null)
            .Select(card => new { ChunkId = card.SourceChunkId!.Value, card.Front })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(row => row.ChunkId)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<string>)group.Select(row => row.Front).ToList());
    }

    public async Task AddAsync(IReadOnlyList<Card> cards, CancellationToken cancellationToken = default)
    {
        context.Cards.AddRange(cards);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task AddReviewAsync(CardReview review, CancellationToken cancellationToken = default)
    {
        if (!await context.Cards.AnyAsync(card => card.Id == review.CardId, cancellationToken))
        {
            throw new CardNotFoundException(review.CardId);
        }

        context.CardReviews.Add(review);
        await context.SaveChangesAsync(cancellationToken);
    }
}
