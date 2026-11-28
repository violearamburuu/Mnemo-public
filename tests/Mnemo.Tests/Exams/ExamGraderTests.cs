using Microsoft.Extensions.Time.Testing;
using Mnemo.Application.Exams;
using Mnemo.Application.Llm;
using Mnemo.Domain.Exams;
using Mnemo.Tests.Llm;
using static Mnemo.Tests.Exams.ExamTestData;

namespace Mnemo.Tests.Exams;

public class ExamGraderTests
{
    private static readonly LlmOptions Options = new() { ApiKey = "test" };
    private static readonly DateTimeOffset Now = new(2026, 11, 28, 18, 0, 0, TimeSpan.Zero);

    // Q1 multiple choice (correct = "Sesgo alto"), Q2 and Q3 open.
    private static readonly Exam Exam = new(SubjectId,
    [
        new ExamQuestion(1, QuestionType.MultipleChoice, "¿Qué causa el underfitting?",
            ["Varianza alta", "Sesgo alto", "Muchos datos", "Regularización baja"], 1, "Un modelo demasiado simple tiene sesgo alto.", Chunk(10)),
        new ExamQuestion(2, QuestionType.Open, "Explicá el bagging.", [], null, "Bootstrap + promedio; baja la varianza.", Chunk(11)),
        new ExamQuestion(3, QuestionType.Open, "¿Qué es el boosting?", [], null, "Modelos secuenciales que corrigen errores.", Chunk(12)),
    ]);

    private readonly FakeStore _store = new();

    [Fact]
    public async Task Grade_MultipleChoice_IsGradedLocally()
    {
        var llm = new FakeLlmClient();

        var result = await CreateGrader(llm).GradeAsync(Exam, [new ExamAnswer(1, SelectedOption: 1)]);

        var first = result.Results[0];
        Assert.Equal((100, AnswerVerdict.Correct, "Sesgo alto"), (first.Score, first.Verdict, first.UserAnswer));
        Assert.StartsWith("¡Correcto!", first.Feedback);
        Assert.Empty(llm.Requests); // the open questions were left empty
    }

    [Fact]
    public async Task Grade_WrongMultipleChoice_ShowsTheCorrectOption()
    {
        var result = await CreateGrader(new FakeLlmClient()).GradeAsync(Exam, [new ExamAnswer(1, SelectedOption: 0)]);

        var first = result.Results[0];
        Assert.Equal((0, AnswerVerdict.Incorrect), (first.Score, first.Verdict));
        Assert.Contains("«Sesgo alto»", first.Feedback);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(4)]
    [InlineData(-1)]
    public async Task Grade_MissingOrInvalidOption_IsIncorrect(int? selected)
    {
        var result = await CreateGrader(new FakeLlmClient()).GradeAsync(Exam, [new ExamAnswer(1, SelectedOption: selected)]);

        Assert.Equal(AnswerVerdict.Incorrect, result.Results[0].Verdict);
        Assert.StartsWith("No elegiste", result.Results[0].Feedback);
    }

    [Fact]
    public async Task Grade_OpenAnswers_AreGradedInOneCall()
    {
        var llm = new FakeLlmClient().Reply("""
            {"grades": [
              {"number": 2, "score": 85, "feedback": "Bien explicado.", "missing": ""},
              {"number": 3, "score": 50, "feedback": "Incompleto.", "missing": "Que son secuenciales."}
            ]}
            """);

        var result = await CreateGrader(llm).GradeAsync(Exam,
            [new ExamAnswer(2, "Se entrenan modelos con bootstrap y se promedian."), new ExamAnswer(3, "Combina modelos.")]);

        var request = Assert.Single(llm.Requests);
        Assert.Equal("mnemo-exam", request.Model);
        Assert.Contains("Question 2: Explicá el bagging.", request.UserPrompt);
        Assert.Contains("Student's answer: Combina modelos.", request.UserPrompt);
        Assert.Contains("Expected key points: Modelos secuenciales que corrigen errores.", request.UserPrompt);
        Assert.Equal((85, AnswerVerdict.Correct), (result.Results[1].Score, result.Results[1].Verdict));
        Assert.Equal((50, AnswerVerdict.Partial, "Que son secuenciales."),
            (result.Results[2].Score, result.Results[2].Verdict, result.Results[2].Missing));
    }

    [Fact]
    public async Task Grade_EmptyOpenAnswer_IsIncorrectWithoutAskingTheModel()
    {
        var llm = new FakeLlmClient().Reply("""{"grades": [{"number": 2, "score": 90, "feedback": "Bien.", "missing": ""}]}""");

        var result = await CreateGrader(llm).GradeAsync(Exam, [new ExamAnswer(2, "Algo"), new ExamAnswer(3, "   ")]);

        Assert.DoesNotContain("Question 3", Assert.Single(llm.Requests).UserPrompt);
        Assert.Equal((0, AnswerVerdict.Incorrect), (result.Results[2].Score, result.Results[2].Verdict));
        Assert.Equal("Modelos secuenciales que corrigen errores.", result.Results[2].Missing);
    }

    [Theory]
    [InlineData(150, 100)]
    [InlineData(-20, 0)]
    [InlineData(79.6, 80)]
    public async Task Grade_ScoreIsRoundedAndClamped(double modelScore, int expected)
    {
        var llm = new FakeLlmClient().Reply($$"""{"grades": [{"number": 2, "score": {{modelScore.ToString(System.Globalization.CultureInfo.InvariantCulture)}}, "feedback": "Ok.", "missing": ""}]}""");

        var result = await CreateGrader(llm).GradeAsync(Exam, [new ExamAnswer(2, "Algo")]);

        Assert.Equal(expected, result.Results[1].Score);
        Assert.Equal(GradingScale.VerdictFor(expected), result.Results[1].Verdict);
    }

    [Fact]
    public async Task Grade_MissingGradeInReply_IsRetried()
    {
        var llm = new FakeLlmClient()
            .Reply("""{"grades": [{"number": 2, "score": 70, "feedback": "Ok.", "missing": ""}]}""")
            .Reply("""{"grades": [{"number": 2, "score": 70, "feedback": "Ok.", "missing": ""}, {"number": 3, "score": 10, "feedback": "No.", "missing": "Todo."}]}""");

        var result = await CreateGrader(llm).GradeAsync(Exam, [new ExamAnswer(2, "A"), new ExamAnswer(3, "B")]);

        Assert.Equal(2, llm.Requests.Count);
        Assert.Equal(10, result.Results[2].Score);
    }

    [Fact]
    public async Task Grade_StoresOneAttemptPerQuestion()
    {
        var llm = new FakeLlmClient().Reply("""{"grades": [{"number": 2, "score": 60, "feedback": "Casi.", "missing": "La varianza."}]}""");

        await CreateGrader(llm).GradeAsync(Exam, [new ExamAnswer(1, SelectedOption: 1), new ExamAnswer(2, "Promedios")]);

        Assert.Equal(3, _store.Saved.Count);
        var open = _store.Saved[1];
        Assert.Equal(SubjectId, open.SubjectId);
        Assert.Equal(11, open.SourceChunkId);
        Assert.Equal("Nota 1", open.SourceNoteTitle);
        Assert.Equal(QuestionType.Open, open.QuestionType);
        Assert.Equal("Promedios", open.UserAnswer);
        Assert.Equal("Casi.\nFaltó: La varianza.", open.Feedback);
        Assert.Equal(Now, open.AnsweredAt);
    }

    [Fact]
    public async Task Grade_ModelFailure_StoresNothing()
    {
        var llm = new FakeLlmClient().Throw(LlmErrorKind.RateLimited);

        await Assert.ThrowsAsync<LlmException>(() => CreateGrader(llm).GradeAsync(Exam, [new ExamAnswer(2, "Algo")]));

        Assert.Empty(_store.Saved);
    }

    [Fact]
    public async Task Grade_TotalScoreIsTheAverage()
    {
        var llm = new FakeLlmClient().Reply("""{"grades": [{"number": 2, "score": 50, "feedback": "Ok.", "missing": ""}]}""");

        var result = await CreateGrader(llm).GradeAsync(Exam, [new ExamAnswer(1, SelectedOption: 1), new ExamAnswer(2, "Algo")]);

        Assert.Equal(50, result.TotalScore); // (100 + 50 + 0) / 3
    }

    [Fact]
    public async Task Grade_TooLongAnswer_IsRejected()
    {
        var answer = new ExamAnswer(2, new string('a', ExamGrader.MaxAnswerLength + 1));

        await Assert.ThrowsAsync<ArgumentException>(() => CreateGrader(new FakeLlmClient()).GradeAsync(Exam, [answer]));
    }

    private ExamGrader CreateGrader(FakeLlmClient llm) =>
        new(new StructuredLlmCaller(llm), _store, Options, new FakeTimeProvider(Now));

    private sealed class FakeStore : IExamAttemptStore
    {
        public List<ExamAttempt> Saved { get; } = [];

        public Task SaveAsync(IReadOnlyList<ExamAttempt> attempts, CancellationToken cancellationToken = default)
        {
            Saved.AddRange(attempts);
            return Task.CompletedTask;
        }
    }
}
