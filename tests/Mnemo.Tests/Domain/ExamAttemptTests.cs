using Mnemo.Domain.Exams;

namespace Mnemo.Tests.Domain;

public class ExamAttemptTests
{
    [Theory]
    [InlineData(ExamAttempt.MinScore)]
    [InlineData(ExamAttempt.MaxScore)]
    public void Constructor_AcceptsScoresInRange(int score)
    {
        var attempt = CreateAttempt(score);

        Assert.Equal(score, attempt.Score);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void Constructor_RejectsScoresOutOfRange(int score)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CreateAttempt(score));
    }

    private static ExamAttempt CreateAttempt(int score) => new(
        subjectId: 1,
        sourceChunkId: 10,
        sourceNoteTitle: "Sesgo y Varianza",
        sourceHeading: "Sesgo › Definición",
        QuestionType.Open,
        question: "¿Qué es el sesgo?",
        userAnswer: "El error por supuestos simplificados.",
        score,
        AnswerVerdict.Correct,
        feedback: "Bien.",
        answeredAt: DateTimeOffset.UnixEpoch);
}
