namespace Mnemo.Domain.Exams;

/// <summary>
/// One answered exam question. Stored so a later version can find weak topics per subject.
/// The source is kept both as a link (<see cref="SourceChunkId"/>, cleared if the chunk is
/// re-imported away) and as text, so the history still reads well after the notes change.
/// </summary>
public class ExamAttempt
{
    public const int MinScore = 0;
    public const int MaxScore = 100;

    // Required by EF Core.
    private ExamAttempt()
    {
        Question = string.Empty;
        UserAnswer = string.Empty;
        Feedback = string.Empty;
        SourceNoteTitle = string.Empty;
        SourceHeading = string.Empty;
    }

    public ExamAttempt(
        int subjectId,
        int? sourceChunkId,
        string sourceNoteTitle,
        string sourceHeading,
        QuestionType questionType,
        string question,
        string userAnswer,
        int score,
        AnswerVerdict verdict,
        string feedback,
        DateTimeOffset answeredAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(question);
        ArgumentNullException.ThrowIfNull(userAnswer);
        ArgumentNullException.ThrowIfNull(feedback);
        ArgumentOutOfRangeException.ThrowIfLessThan(score, MinScore);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(score, MaxScore);

        SubjectId = subjectId;
        SourceChunkId = sourceChunkId;
        SourceNoteTitle = sourceNoteTitle ?? string.Empty;
        SourceHeading = sourceHeading ?? string.Empty;
        QuestionType = questionType;
        Question = question;
        UserAnswer = userAnswer;
        Score = score;
        Verdict = verdict;
        Feedback = feedback;
        AnsweredAt = answeredAt;
    }

    public int Id { get; private set; }
    public int SubjectId { get; private set; }
    public int? SourceChunkId { get; private set; }
    public string SourceNoteTitle { get; private set; }
    public string SourceHeading { get; private set; }
    public QuestionType QuestionType { get; private set; }
    public string Question { get; private set; }
    public string UserAnswer { get; private set; }

    /// <summary>0 to 100.</summary>
    public int Score { get; private set; }

    public AnswerVerdict Verdict { get; private set; }
    public string Feedback { get; private set; }
    public DateTimeOffset AnsweredAt { get; private set; }
}
