using Mnemo.Domain.Cards;

namespace Mnemo.Application.Cards;

/// <summary>A card as shown when studying, with a summary of how it went last time.</summary>
/// <param name="LastRating">The most recent rating; null if the card was never reviewed.</param>
public sealed record DeckCard(
    int Id,
    string Front,
    string Back,
    int? SourceNoteId,
    int? SourceChunkId,
    string SourceNoteTitle,
    string SourceHeading,
    CardRating? LastRating,
    DateTimeOffset? LastReviewedAt,
    int ReviewCount)
{
    public bool IsNew => LastRating is null;
}
