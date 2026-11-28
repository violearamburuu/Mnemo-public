namespace Mnemo.Application.Exams;

/// <param name="NoteId">Optional: only ask about this note of the subject.</param>
public sealed record ExamRequest(int SubjectId, int? NoteId = null, int QuestionCount = ExamRequest.DefaultQuestionCount)
{
    public const int DefaultQuestionCount = 5;
    public const int MinQuestionCount = 1;
    public const int MaxQuestionCount = 10;
}
