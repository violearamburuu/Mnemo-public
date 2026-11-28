using Mnemo.Application.Asking;
using Mnemo.Application.Llm;
using Mnemo.Application.Retrieval;
using Mnemo.Domain.Notes;
using Mnemo.Tests.Llm;

namespace Mnemo.Tests.Asking;

public class AskServiceTests
{
    private const int SubjectId = 3;
    private static readonly LlmOptions Options = new() { ApiKey = "test" };

    private static readonly RetrievedChunk Bias = Chunk(10, "Sesgo y Varianza", ["Sesgo"], "El sesgo es el error por supuestos simplificados.");
    private static readonly RetrievedChunk Variance = Chunk(11, "Sesgo y Varianza", ["Varianza"], "La varianza mide la sensibilidad a los datos.");

    [Fact]
    public async Task Ask_ReturnsTheAnswerWithItsCitationsMappedToChunks()
    {
        var llm = new FakeLlmClient().Reply("""
            {"found": true, "answer": "El sesgo es el error por supuestos simplificados [1].", "citations": [1]}
            """);

        var result = await CreateService(llm, Bias, Variance).AskAsync(SubjectId, "¿Qué es el sesgo?");

        Assert.Equal(AskOutcome.Answered, result.Outcome);
        Assert.Equal("El sesgo es el error por supuestos simplificados [1].", result.Answer);
        var citation = Assert.Single(result.Citations);
        Assert.Equal(1, citation.Number);
        Assert.Equal(Bias, citation.Chunk);
    }

    [Fact]
    public async Task Ask_SendsNumberedExcerptsAndTheQuestionToTheAnswerAlias()
    {
        var llm = new FakeLlmClient().Reply("""{"found": true, "answer": "Ver [2].", "citations": [2]}""");

        await CreateService(llm, Bias, Variance).AskAsync(SubjectId, "  ¿Qué es la varianza?  ");

        var request = Assert.Single(llm.Requests);
        Assert.Equal("mnemo-answer", request.Model);
        Assert.True(request.ExpectJson);
        Assert.Contains("[1] Nota: Sesgo y Varianza — Sección: Sesgo", request.UserPrompt);
        Assert.Contains("[2] Nota: Sesgo y Varianza — Sección: Varianza", request.UserPrompt);
        Assert.EndsWith("Question: ¿Qué es la varianza?" + Environment.NewLine, request.UserPrompt);
        Assert.Contains("ONLY with information found in the numbered excerpts", request.SystemPrompt);
    }

    [Fact]
    public async Task Ask_ModelSaysNotFound_ReturnsNotInNotes()
    {
        var llm = new FakeLlmClient().Reply("""{"found": false, "answer": "", "citations": []}""");

        var result = await CreateService(llm, Bias).AskAsync(SubjectId, "¿Qué es una red neuronal?");

        Assert.Equal(AskOutcome.NotInNotes, result.Outcome);
        Assert.Empty(result.Citations);
    }

    [Fact]
    public async Task Ask_NoMatchingChunks_ReturnsNotInNotesWithoutCallingTheModel()
    {
        var llm = new FakeLlmClient();

        var result = await CreateService(llm).AskAsync(SubjectId, "¿Qué es el teorema de Bayes?");

        Assert.Equal(AskOutcome.NotInNotes, result.Outcome);
        Assert.Empty(llm.Requests);
    }

    [Fact]
    public async Task Ask_DropsCitationsThatPointToNoExcerpt()
    {
        var llm = new FakeLlmClient().Reply("""
            {"found": true, "answer": "Sesgo [1] y algo inventado [7].", "citations": [1, 7]}
            """);

        var result = await CreateService(llm, Bias, Variance).AskAsync(SubjectId, "sesgo");

        Assert.Equal("Sesgo [1] y algo inventado.", result.Answer);
        Assert.Equal([1], result.Citations.Select(c => c.Number));
    }

    [Fact]
    public async Task Ask_HugeCitationNumber_IsDroppedWithoutCrashing()
    {
        var llm = new FakeLlmClient().Reply("""{"found": true, "answer": "Sí [1] [99999999999].", "citations": [1]}""");

        var result = await CreateService(llm, Bias).AskAsync(SubjectId, "sesgo");

        Assert.Equal("Sí [1].", result.Answer);
    }

    [Fact]
    public async Task Ask_UsesMarkersInTheTextEvenIfTheListIsMissingThem()
    {
        var llm = new FakeLlmClient().Reply("""{"found": true, "answer": "Uno [1] y dos [2].", "citations": [1]}""");

        var result = await CreateService(llm, Bias, Variance).AskAsync(SubjectId, "sesgo y varianza");

        Assert.Equal([1, 2], result.Citations.Select(c => c.Number));
    }

    [Fact]
    public async Task Ask_AnswerWithoutAnyValidCitation_IsRetried()
    {
        var llm = new FakeLlmClient()
            .Reply("""{"found": true, "answer": "El sesgo es un error.", "citations": []}""")
            .Reply("""{"found": true, "answer": "El sesgo es un error [1].", "citations": [1]}""");

        var result = await CreateService(llm, Bias).AskAsync(SubjectId, "sesgo");

        Assert.Equal(2, llm.Requests.Count);
        Assert.Contains("must cite at least one excerpt", llm.Requests[1].PreviousAttempt!.Problem);
        Assert.Single(result.Citations);
    }

    [Fact]
    public async Task Ask_TwoInvalidReplies_Throw()
    {
        var llm = new FakeLlmClient().Reply("no json").Reply("""{"found": true, "answer": ""}""");

        var exception = await Assert.ThrowsAsync<LlmException>(() => CreateService(llm, Bias).AskAsync(SubjectId, "sesgo"));

        Assert.Equal(LlmErrorKind.InvalidResponse, exception.Kind);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Ask_EmptyQuestion_IsRejected(string question)
    {
        await Assert.ThrowsAnyAsync<ArgumentException>(() => CreateService(new FakeLlmClient(), Bias).AskAsync(SubjectId, question));
    }

    [Fact]
    public async Task Ask_TooLongQuestion_IsRejected()
    {
        var question = new string('a', AskService.MaxQuestionLength + 1);

        await Assert.ThrowsAsync<ArgumentException>(() => CreateService(new FakeLlmClient(), Bias).AskAsync(SubjectId, question));
    }

    [Fact]
    public async Task Ask_SearchesOnlyTheGivenSubject()
    {
        var retriever = new FakeRetriever([Bias]);
        var llm = new FakeLlmClient().Reply("""{"found": true, "answer": "Sí [1].", "citations": [1]}""");

        await new AskService(retriever, new StructuredLlmCaller(llm), Options).AskAsync(SubjectId, "sesgo");

        Assert.Equal([SubjectId], retriever.SearchedSubjects);
    }

    [Fact]
    public async Task Ask_AddsTheOutlinesOfMatchingNotesAfterTheSections()
    {
        var outline = new NoteOutline(7, SubjectId, 70, "Patrones GOF - Creacionales", ["Singleton", "Factory Method", "Builder"]);
        var llm = new FakeLlmClient().Reply("""
            {"found": true, "answer": "Vimos Singleton, Factory Method y Builder [3].", "citations": [3]}
            """);
        var service = new AskService(new FakeRetriever([Bias, Variance], [outline]), new StructuredLlmCaller(llm), Options);

        var result = await service.AskAsync(SubjectId, "¿Qué patrones creacionales vimos?");

        var prompt = llm.Requests[0].UserPrompt;
        Assert.Contains("[3] Nota: Patrones GOF - Creacionales — Sección: Índice de la nota", prompt);
        Assert.Contains("- Singleton\n- Factory Method\n- Builder", prompt.ReplaceLineEndings("\n"));
        var citation = Assert.Single(result.Citations);
        Assert.Equal(70, citation.Chunk.ChunkId); // links to the top of the note
        Assert.Equal(7, citation.Chunk.NoteId);
    }

    [Fact]
    public async Task Ask_SkipsOutlinesWithASingleTopic()
    {
        var outline = new NoteOutline(7, SubjectId, 70, "Deploy", ["IIS"]);
        var llm = new FakeLlmClient().Reply("""{"found": true, "answer": "Sí [1].", "citations": [1]}""");
        var service = new AskService(new FakeRetriever([Bias], [outline]), new StructuredLlmCaller(llm), Options);

        await service.AskAsync(SubjectId, "¿Deploy?");

        Assert.DoesNotContain("Índice de la nota", llm.Requests[0].UserPrompt);
    }

    private static AskService CreateService(FakeLlmClient llm, params RetrievedChunk[] chunks) =>
        new(new FakeRetriever(chunks), new StructuredLlmCaller(llm), Options);

    private static RetrievedChunk Chunk(int id, string title, string[] headings, string text) =>
        new(id, NoteId: 1, SubjectId, title, new HeadingPath(headings), text);

    private sealed class FakeRetriever(IReadOnlyList<RetrievedChunk> chunks, IReadOnlyList<NoteOutline>? outlines = null) : IChunkRetriever
    {
        public Task<IReadOnlyList<NoteOutline>> FindOutlinesAsync(
            int subjectId, string question, int limit = IChunkRetriever.DefaultOutlineLimit, CancellationToken cancellationToken = default) =>
            Task.FromResult(outlines ?? []);

        public List<int> SearchedSubjects { get; } = [];

        public Task<IReadOnlyList<RetrievedChunk>> SearchAsync(
            int subjectId, string question, int limit = IChunkRetriever.DefaultLimit, CancellationToken cancellationToken = default)
        {
            SearchedSubjects.Add(subjectId);
            return Task.FromResult(chunks);
        }
    }
}
