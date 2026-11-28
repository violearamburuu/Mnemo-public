using System.Text.Json;
using System.Text.RegularExpressions;
using Mnemo.Application.Cards;
using Mnemo.Application.Exams;
using Mnemo.Application.Llm;
using Mnemo.Application.Retrieval;
using Mnemo.Domain.Cards;
using Mnemo.Tests.Llm;
using static Mnemo.Tests.Exams.ExamTestData;

namespace Mnemo.Tests.Cards;

public partial class CardGeneratorTests
{
    private static readonly LlmOptions Options = new() { ApiKey = "test" };
    private static readonly RetrievedChunk[] Chunks =
        [Chunk(1, topic: "A"), Chunk(2, topic: "B"), Chunk(3, topic: "C"), Chunk(4, topic: "D")];

    [Fact]
    public async Task Generate_SavesOneCardPerSlotWithItsSource()
    {
        var store = new FakeCardStore();
        var llm = new FakeLlmClient().Reply(ValidCardsReply);

        var created = await CreateGenerator(llm, store).GenerateAsync(new CardRequest(SubjectId, CardCount: 4));

        Assert.Equal(4, created);
        Assert.Equal(4, store.Added.Count);
        Assert.All(store.Added, card =>
        {
            Assert.Equal(SubjectId, card.SubjectId);
            Assert.StartsWith("¿Pregunta", card.Front);
            Assert.Equal("Respuesta.", card.Back);
            Assert.Equal($"Nota {card.SourceNoteId}", card.SourceNoteTitle);
        });
        Assert.Equal([1, 2, 3, 4], store.Added.Select(card => card.SourceChunkId!.Value).Order());
    }

    [Fact]
    public async Task Generate_UsesTheExamAliasAndAsksForJson()
    {
        var llm = new FakeLlmClient().Reply(ValidCardsReply);

        await CreateGenerator(llm).GenerateAsync(new CardRequest(SubjectId, CardCount: 2));

        var request = Assert.Single(llm.Requests);
        Assert.Equal("mnemo-exam", request.Model);
        Assert.True(request.ExpectJson);
        Assert.Equal(2, SlotCount(request));
    }

    [Fact]
    public async Task Generate_PrefersSectionsThatHaveNoCardsYet()
    {
        var store = new FakeCardStore { Fronts = { [1] = ["¿Ya existe?"], [2] = ["¿También?"] } };
        var llm = new FakeLlmClient().Reply(ValidCardsReply);

        await CreateGenerator(llm, store).GenerateAsync(new CardRequest(SubjectId, CardCount: 2));

        Assert.Equal([3, 4], store.Added.Select(card => card.SourceChunkId!.Value).Order());
    }

    [Fact]
    public async Task Generate_ListsExistingCardsSoTheModelDoesNotRepeatThem()
    {
        var store = new FakeCardStore { Fronts = { [1] = ["¿Qué es el sesgo?"] } };
        var llm = new FakeLlmClient().Reply(ValidCardsReply);

        // More cards than uncovered sections, so covered sections are used too.
        await CreateGenerator(llm, store).GenerateAsync(new CardRequest(SubjectId, CardCount: 4));

        Assert.Contains("Existing cards from this excerpt (do not repeat):\n- ¿Qué es el sesgo?",
            llm.Requests[0].UserPrompt.ReplaceLineEndings("\n"));
    }

    [Fact]
    public async Task Generate_RetriesOnceWhenACardIsMissingItsAnswer()
    {
        var store = new FakeCardStore();
        var llm = new FakeLlmClient()
            .Reply(JsonSerializer.Serialize(new { cards = new[] { new { number = 1, front = "¿Algo?", back = "" } } }))
            .Reply(ValidCardsReply);

        await CreateGenerator(llm, store).GenerateAsync(new CardRequest(SubjectId, CardCount: 1));

        Assert.Equal(2, llm.Requests.Count);
        Assert.Contains("needs a \"back\"", llm.Requests[1].PreviousAttempt!.Problem);
        Assert.Single(store.Added);
    }

    [Fact]
    public async Task Generate_SavesNothingWhenTheModelFailsTwice()
    {
        var store = new FakeCardStore();
        var llm = new FakeLlmClient().Reply("no es json").Reply("{\"cards\": []}");

        await Assert.ThrowsAsync<LlmException>(() =>
            CreateGenerator(llm, store).GenerateAsync(new CardRequest(SubjectId, CardCount: 1)));
        Assert.Empty(store.Added);
    }

    [Fact]
    public async Task Generate_FailsWhenTheSubjectHasNoNotes()
    {
        var generator = CreateGenerator(new FakeLlmClient(), catalog: new FakeCatalog([]));

        await Assert.ThrowsAsync<NoNotesForExamException>(() => generator.GenerateAsync(new CardRequest(SubjectId)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(16)]
    public async Task Generate_RejectsCardCountsOutOfRange(int count)
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            CreateGenerator(new FakeLlmClient()).GenerateAsync(new CardRequest(SubjectId, CardCount: count)));
    }

    [GeneratedRegex(@"^Slot \d+$", RegexOptions.Multiline)]
    private static partial Regex SlotLine();

    private static int SlotCount(LlmRequest request) => SlotLine().Matches(request.UserPrompt.ReplaceLineEndings("\n")).Count;

    private static string ValidCardsReply(LlmRequest request) =>
        JsonSerializer.Serialize(new
        {
            cards = Enumerable.Range(1, SlotCount(request))
                .Select(number => new { number, front = $"¿Pregunta {number}?", back = "Respuesta." }),
        });

    private static CardGenerator CreateGenerator(FakeLlmClient llm, FakeCardStore? store = null, FakeCatalog? catalog = null) =>
        new(catalog ?? new FakeCatalog(Chunks), store ?? new FakeCardStore(), new ExamChunkSampler(new Random(1)),
            new StructuredLlmCaller(llm), Options, TimeProvider.System);

    private sealed class FakeCatalog(IReadOnlyList<RetrievedChunk> chunks) : IChunkCatalog
    {
        public Task<IReadOnlyList<RetrievedChunk>> GetChunksAsync(int subjectId, int? noteId = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(chunks);
    }

    private sealed class FakeCardStore : ICardStore
    {
        public Dictionary<int, IReadOnlyList<string>> Fronts { get; } = [];
        public List<Card> Added { get; } = [];

        public Task<IReadOnlyList<DeckCard>> GetDeckAsync(int subjectId, int? noteId = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyDictionary<int, IReadOnlyList<string>>> GetFrontsByChunkAsync(int subjectId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyDictionary<int, IReadOnlyList<string>>>(Fronts);

        public Task AddAsync(IReadOnlyList<Card> cards, CancellationToken cancellationToken = default)
        {
            Added.AddRange(cards);
            return Task.CompletedTask;
        }

        public Task AddReviewAsync(CardReview review, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
