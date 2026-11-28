namespace Mnemo.Domain.Cards;

/// <summary>One time the student reviewed a card. The full history is kept for spaced repetition later.</summary>
public class CardReview
{
    // Required by EF Core.
    private CardReview()
    {
    }

    public CardReview(int cardId, CardRating rating, DateTimeOffset reviewedAt)
    {
        if (!Enum.IsDefined(rating))
        {
            throw new ArgumentOutOfRangeException(nameof(rating), rating, "Unknown rating.");
        }

        CardId = cardId;
        Rating = rating;
        ReviewedAt = reviewedAt;
    }

    public int Id { get; private set; }
    public int CardId { get; private set; }
    public CardRating Rating { get; private set; }
    public DateTimeOffset ReviewedAt { get; private set; }
}
