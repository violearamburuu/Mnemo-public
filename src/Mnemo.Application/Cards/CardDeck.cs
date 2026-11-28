using Mnemo.Domain.Cards;

namespace Mnemo.Application.Cards;

/// <summary>
/// Picks which cards to study next. Not spaced repetition yet, just a sensible order:
/// new cards first, then the ones the student didn't know, then "más o menos", then known ones;
/// within each group, the card reviewed longest ago comes first.
/// </summary>
public static class CardDeck
{
    public const int DefaultSessionSize = 10;

    public static IReadOnlyList<DeckCard> PickSession(IReadOnlyList<DeckCard> cards, int size = DefaultSessionSize)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size);
        return cards
            .OrderBy(Priority)
            .ThenBy(card => card.LastReviewedAt ?? DateTimeOffset.MinValue)
            .ThenBy(card => card.Id)
            .Take(size)
            .ToList();
    }

    private static int Priority(DeckCard card) => card.LastRating switch
    {
        null => 0,
        CardRating.Forgot => 1,
        CardRating.Partial => 2,
        _ => 3,
    };
}
