using Mnemo.Domain.Cards;

namespace Mnemo.Application.Cards;

public interface ICardStore
{
    /// <param name="noteId">Only cards written from this note; null for the whole subject.</param>
    Task<IReadOnlyList<DeckCard>> GetDeckAsync(int subjectId, int? noteId = null, CancellationToken cancellationToken = default);

    /// <summary>The fronts of the existing cards of a subject, grouped by the chunk they came from.</summary>
    Task<IReadOnlyDictionary<int, IReadOnlyList<string>>> GetFrontsByChunkAsync(int subjectId, CancellationToken cancellationToken = default);

    Task AddAsync(IReadOnlyList<Card> cards, CancellationToken cancellationToken = default);

    /// <exception cref="CardNotFoundException">No card has that id.</exception>
    Task AddReviewAsync(CardReview review, CancellationToken cancellationToken = default);
}
