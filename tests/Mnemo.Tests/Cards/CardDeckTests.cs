using Mnemo.Application.Cards;
using Mnemo.Domain.Cards;

namespace Mnemo.Tests.Cards;

public class CardDeckTests
{
    private static readonly DateTimeOffset Day1 = new(2026, 11, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void PickSession_PutsNewCardsFirstThenForgottenThenPartialThenKnown()
    {
        var cards = new[]
        {
            Card(1, CardRating.Knew, Day1),
            Card(2, CardRating.Partial, Day1),
            Card(3, null, null),
            Card(4, CardRating.Forgot, Day1),
        };

        var session = CardDeck.PickSession(cards);

        Assert.Equal([3, 4, 2, 1], session.Select(card => card.Id));
    }

    [Fact]
    public void PickSession_ShowsTheCardReviewedLongestAgoFirstWithinAGroup()
    {
        var cards = new[]
        {
            Card(1, CardRating.Forgot, Day1.AddDays(2)),
            Card(2, CardRating.Forgot, Day1),
            Card(3, CardRating.Forgot, Day1.AddDays(1)),
        };

        Assert.Equal([2, 3, 1], CardDeck.PickSession(cards).Select(card => card.Id));
    }

    [Fact]
    public void PickSession_TakesAtMostTheSessionSize()
    {
        var cards = Enumerable.Range(1, 25).Select(id => Card(id, null, null)).ToList();

        var session = CardDeck.PickSession(cards, size: 10);

        Assert.Equal(Enumerable.Range(1, 10), session.Select(card => card.Id));
    }

    [Fact]
    public void PickSession_ReturnsNothingForAnEmptyDeck()
    {
        Assert.Empty(CardDeck.PickSession([]));
    }

    private static DeckCard Card(int id, CardRating? lastRating, DateTimeOffset? lastReviewedAt) =>
        new(id, $"¿Pregunta {id}?", "Respuesta", 1, 1, "Nota", "Sección", lastRating, lastReviewedAt,
            lastRating is null ? 0 : 1);
}
