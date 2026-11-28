using Mnemo.Domain.Cards;

namespace Mnemo.Application.Cards;

/// <summary>What the cards page needs: how many cards there are, the next session, and saving ratings.</summary>
public sealed class CardStudyService(ICardStore store, TimeProvider timeProvider)
{
    public async Task<DeckOverview> GetOverviewAsync(
        int subjectId, int? noteId = null, int sessionSize = CardDeck.DefaultSessionSize, CancellationToken cancellationToken = default)
    {
        var cards = await store.GetDeckAsync(subjectId, noteId, cancellationToken);
        return new DeckOverview(
            cards.Count,
            cards.Count(card => card.IsNew),
            cards.Count(card => card.LastRating == CardRating.Forgot),
            CardDeck.PickSession(cards, sessionSize));
    }

    /// <exception cref="CardNotFoundException">The card no longer exists.</exception>
    public Task RateAsync(int cardId, CardRating rating, CancellationToken cancellationToken = default) =>
        store.AddReviewAsync(new CardReview(cardId, rating, timeProvider.GetUtcNow()), cancellationToken);
}

/// <param name="ForgottenCount">Cards whose last rating was "no la sabía".</param>
public sealed record DeckOverview(int TotalCount, int NewCount, int ForgottenCount, IReadOnlyList<DeckCard> Session);
