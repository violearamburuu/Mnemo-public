using System.Text.Json;
using Mnemo.Application.Exams;
using Mnemo.Application.Llm;
using Mnemo.Application.Retrieval;
using Mnemo.Domain.Exams;
using Mnemo.Tests.Llm;
using static Mnemo.Tests.Exams.ExamTestData;

namespace Mnemo.Tests.Exams;

public class ExamGeneratorTests
{
    private static readonly LlmOptions Options = new() { ApiKey = "test" };
    private static readonly RetrievedChunk[] Chunks =
        [Chunk(1, topic: "A"), Chunk(2, topic: "B"), Chunk(3, topic: "C"), Chunk(4, topic: "D"), Chunk(5, topic: "E")];

    [Fact]
    public async Task Generate_ReturnsTheRequestedNumberOfQuestionsWithTheirSources()
    {
        var llm = new FakeLlmClient().Reply(ValidExamReply);

        var exam = await CreateGenerator(llm).GenerateAsync(new ExamRequest(SubjectId));

        Assert.Equal(SubjectId, exam.SubjectId);
        Assert.Equal(ExamRequest.DefaultQuestionCount, exam.Questions.Count);
        Assert.Equal([1, 2, 3, 4, 5], exam.Questions.Select(q => q.Number));
        Assert.Equal(Chunks.Select(c => c.ChunkId).Order(), exam.Questions.Select(q => q.Source.ChunkId).Order());
    }

    [Fact]
    public async Task Generate_MixesMultipleChoiceAndOpenQuestions()
    {
        var llm = new FakeLlmClient().Reply(ValidExamReply);

        var exam = await CreateGenerator(llm).GenerateAsync(new ExamRequest(SubjectId, QuestionCount: 5));

        Assert.Equal(3, exam.Questions.Count(q => q.Type == QuestionType.MultipleChoice));
        Assert.Equal(2, exam.Questions.Count(q => q.Type == QuestionType.Open));
        Assert.Equal(["multiple_choice", "multiple_choice", "multiple_choice", "open", "open"], SlotTypes(llm.Requests[0]).Order());
    }

    [Fact]
    public async Task Generate_ShufflesOptionsButKeepsTrackOfTheCorrectOne()
    {
        var llm = new FakeLlmClient().Reply(ValidExamReply);

        var exam = await CreateGenerator(llm).GenerateAsync(new ExamRequest(SubjectId, QuestionCount: 10));

        var multipleChoice = exam.Questions.Where(q => q.Type == QuestionType.MultipleChoice).ToList();
        Assert.All(multipleChoice, q => Assert.Equal("A", q.Options[q.CorrectOptionIndex!.Value]));
        Assert.Contains(multipleChoice, q => q.CorrectOptionIndex != 0);
        Assert.All(exam.Questions.Where(q => q.Type == QuestionType.Open), q =>
        {
            Assert.Empty(q.Options);
            Assert.Null(q.CorrectOptionIndex);
            Assert.Equal("Puntos clave", q.ExpectedAnswer);
        });
    }

    [Fact]
    public async Task Generate_UsesTheExamAliasAndSendsEachSlotsExcerpt()
    {
        var llm = new FakeLlmClient().Reply(ValidExamReply);

        await CreateGenerator(llm).GenerateAsync(new ExamRequest(SubjectId, QuestionCount: 2));

        var request = Assert.Single(llm.Requests);
        Assert.Equal("mnemo-exam", request.Model);
        Assert.True(request.ExpectJson);
        Assert.Equal(2, SlotTypes(request).Count);
        Assert.Contains("Excerpt (Nota: Nota 1 — Sección:", request.UserPrompt);
    }

    [Fact]
    public async Task Generate_OnlyAsksAboutTheChosenNote()
    {
        var catalog = new FakeCatalog(Chunks);
        var llm = new FakeLlmClient().Reply(ValidExamReply);

        await CreateGenerator(llm, catalog).GenerateAsync(new ExamRequest(SubjectId, NoteId: 7, QuestionCount: 1));

        Assert.Equal((SubjectId, (int?)7), catalog.LastQuery);
    }

    [Theory]
    [InlineData("wrong_count")]
    [InlineData("wrong_type")]
    [InlineData("three_options")]
    [InlineData("duplicate_options")]
    [InlineData("correct_out_of_range")]
    [InlineData("open_without_expected_answer")]
    [InlineData("duplicate_numbers")]
    public async Task Generate_InvalidExam_IsRetriedWithTheProblem(string mistake)
    {
        var llm = new FakeLlmClient().Reply(request => Break(ValidExamReply(request), mistake)).Reply(ValidExamReply);

        var exam = await CreateGenerator(llm).GenerateAsync(new ExamRequest(SubjectId, QuestionCount: 5));

        Assert.Equal(5, exam.Questions.Count);
        Assert.Equal(2, llm.Requests.Count);
        Assert.False(string.IsNullOrWhiteSpace(llm.Requests[1].PreviousAttempt!.Problem));
    }

    [Fact]
    public async Task Generate_NoChunks_Throws()
    {
        var generator = CreateGenerator(new FakeLlmClient(), new FakeCatalog([]));

        await Assert.ThrowsAsync<NoNotesForExamException>(() => generator.GenerateAsync(new ExamRequest(SubjectId)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    public async Task Generate_QuestionCountOutOfRange_IsRejected(int count)
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => CreateGenerator(new FakeLlmClient()).GenerateAsync(new ExamRequest(SubjectId, QuestionCount: count)));
    }

    private static ExamGenerator CreateGenerator(FakeLlmClient llm, FakeCatalog? catalog = null) =>
        new(catalog ?? new FakeCatalog(Chunks), new ExamChunkSampler(new Random(1)), new StructuredLlmCaller(llm),
            Options, new Random(7));

    /// <summary>Takes a valid reply and introduces one kind of mistake.</summary>
    private static string Break(string validReply, string mistake)
    {
        var questions = JsonSerializer.Deserialize<List<Dictionary<string, object?>>>(
            JsonDocument.Parse(validReply).RootElement.GetProperty("questions").GetRawText())!;
        var multipleChoice = questions.First(q => q["type"]!.ToString() == "multiple_choice");
        var open = questions.First(q => q["type"]!.ToString() == "open");
        switch (mistake)
        {
            case "wrong_count": questions.RemoveAt(0); break;
            case "wrong_type": open["type"] = "multiple_choice"; break;
            case "three_options": multipleChoice["options"] = new[] { "A", "B", "C" }; break;
            case "duplicate_options": multipleChoice["options"] = new[] { "A", "a", "C", "D" }; break;
            case "correct_out_of_range": multipleChoice["correct_option"] = 4; break;
            case "open_without_expected_answer": open["expected_answer"] = ""; break;
            case "duplicate_numbers": questions[1]["number"] = 1; break;
        }

        return JsonSerializer.Serialize(new { questions });
    }

    private sealed class FakeCatalog(IReadOnlyList<RetrievedChunk> chunks) : IChunkCatalog
    {
        public (int SubjectId, int? NoteId)? LastQuery { get; private set; }

        public Task<IReadOnlyList<RetrievedChunk>> GetChunksAsync(int subjectId, int? noteId = null, CancellationToken cancellationToken = default)
        {
            LastQuery = (subjectId, noteId);
            return Task.FromResult(chunks);
        }
    }
}
