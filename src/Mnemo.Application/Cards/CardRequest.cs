namespace Mnemo.Application.Cards;

/// <param name="NoteId">Optional: only write cards from this note of the subject.</param>
public sealed record CardRequest(int SubjectId, int? NoteId = null, int CardCount = CardRequest.DefaultCardCount)
{
    public const int DefaultCardCount = 10;
    public const int MinCardCount = 1;
    public const int MaxCardCount = 15;
}
