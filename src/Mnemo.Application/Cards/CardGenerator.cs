using Mnemo.Application.Exams;
using Mnemo.Application.Llm;
using Mnemo.Application.Retrieval;
using Mnemo.Domain.Cards;

namespace Mnemo.Application.Cards;

/// <summary>
/// Writes a batch of quiz cards for one subject (optionally one note) in a single LLM call and saves them.
/// Sections that have no cards yet are used first, so new batches cover new ground.
/// </summary>
public sealed class CardGenerator(
    IChunkCatalog catalog,
    ICardStore store,
    ExamChunkSampler sampler,
    StructuredLlmCaller llm,
    LlmOptions options,
    TimeProvider timeProvider)
{
    /// <returns>The number of cards created.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The card count is outside 1–15.</exception>
    /// <exception cref="NoNotesForExamException">The subject or note has no chunks.</exception>
    /// <exception cref="LlmException">The model failed or kept returning invalid cards.</exception>
    public async Task<int> GenerateAsync(CardRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(request.CardCount, CardRequest.MinCardCount);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(request.CardCount, CardRequest.MaxCardCount);

        var chunks = await catalog.GetChunksAsync(request.SubjectId, request.NoteId, cancellationToken);
        if (chunks.Count == 0)
        {
            throw new NoNotesForExamException(request.SubjectId, request.NoteId);
        }

        var existingFronts = await store.GetFrontsByChunkAsync(request.SubjectId, cancellationToken);
        var slots = sampler.Pick(PreferUncovered(chunks, existingFronts, request.CardCount), request.CardCount);

        var llmRequest = new LlmRequest(options.ExamModel, CardPromptBuilder.SystemPrompt,
            CardPromptBuilder.BuildPrompt(slots, existingFronts), Temperature: 0.7);
        var reply = await llm.CompleteJsonAsync<GeneratedCards>(llmRequest, cards => Validate(cards, slots.Count), cancellationToken);

        var now = timeProvider.GetUtcNow();
        var cards = reply.Cards!
            .OrderBy(card => card.Number)
            .Select((card, index) => ToCard(card, slots[index], request.SubjectId, now))
            .ToList();
        await store.AddAsync(cards, cancellationToken);
        return cards.Count;
    }

    /// <summary>Sections without cards, if there are enough of them for the whole batch; otherwise all sections.</summary>
    private static IReadOnlyList<RetrievedChunk> PreferUncovered(
        IReadOnlyList<RetrievedChunk> chunks, IReadOnlyDictionary<int, IReadOnlyList<string>> existingFronts, int count)
    {
        var uncovered = chunks
            .Where(chunk => chunk.Text.Length >= ExamChunkSampler.MinUsefulLength && !existingFronts.ContainsKey(chunk.ChunkId))
            .ToList();
        return uncovered.Count >= count ? uncovered : chunks;
    }

    private static IReadOnlyList<string> Validate(GeneratedCards reply, int expectedCount)
    {
        if (reply.Cards is null || reply.Cards.Count != expectedCount)
        {
            return [$"\"cards\" must contain exactly {expectedCount} cards."];
        }

        var numbers = reply.Cards.Select(card => card.Number).Order().ToList();
        if (!numbers.SequenceEqual(Enumerable.Range(1, expectedCount)))
        {
            return [$"Card numbers must be 1 to {expectedCount}, each once."];
        }

        var problems = new List<string>();
        foreach (var card in reply.Cards)
        {
            if (string.IsNullOrWhiteSpace(card.Front) || card.Front.Trim().Length > Card.MaxFrontLength)
            {
                problems.Add($"Card {card.Number} needs a \"front\" of 1 to {Card.MaxFrontLength} characters.");
            }

            if (string.IsNullOrWhiteSpace(card.Back) || card.Back.Trim().Length > Card.MaxBackLength)
            {
                problems.Add($"Card {card.Number} needs a \"back\" of 1 to {Card.MaxBackLength} characters.");
            }
        }

        return problems;
    }

    private static Card ToCard(GeneratedCard card, RetrievedChunk source, int subjectId, DateTimeOffset now) =>
        new(subjectId, source.NoteId, source.ChunkId, source.NoteTitle, source.HeadingPath.ToString(),
            card.Front!.Trim(), card.Back!.Trim(), now);

    private sealed record GeneratedCards(List<GeneratedCard>? Cards);

    private sealed record GeneratedCard(int Number, string? Front, string? Back);
}
