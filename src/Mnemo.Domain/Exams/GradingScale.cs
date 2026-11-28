namespace Mnemo.Domain.Exams;

/// <summary>How a 0–100 score maps to a verdict. Decided here, not by the model, so it is always consistent.</summary>
public static class GradingScale
{
    public const int CorrectFrom = 80;
    public const int PartialFrom = 40;

    public static AnswerVerdict VerdictFor(int score) => score switch
    {
        >= CorrectFrom => AnswerVerdict.Correct,
        >= PartialFrom => AnswerVerdict.Partial,
        _ => AnswerVerdict.Incorrect,
    };

    public static int Clamp(int score) => Math.Clamp(score, ExamAttempt.MinScore, ExamAttempt.MaxScore);
}
