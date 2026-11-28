namespace Mnemo.Application.Cards;

/// <summary>The card was deleted (e.g. its subject disappeared in an import) while the student was studying it.</summary>
public sealed class CardNotFoundException(int cardId) : Exception($"Card {cardId} does not exist.")
{
    public int CardId { get; } = cardId;
}
