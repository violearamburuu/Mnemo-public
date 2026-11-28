using Mnemo.Domain.Exams;

namespace Mnemo.Application.Exams;

public sealed record ExamResult(IReadOnlyList<QuestionResult> Results)
{
    /// <summary>Average of the question scores, 0–100.</summary>
    public int TotalScore => Results.Count == 0 ? 0 : (int)Math.Round(Results.Average(result => result.Score));
}

/// <param name="UserAnswer">What the student answered, as text (the option text for multiple choice).</param>
/// <param name="Missing">What a complete answer should have added; empty when nothing.</param>
public sealed record QuestionResult(
    ExamQuestion Question,
    string UserAnswer,
    int Score,
    AnswerVerdict Verdict,
    string Feedback,
    string Missing);
