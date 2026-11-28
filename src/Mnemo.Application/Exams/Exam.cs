using Mnemo.Application.Retrieval;
using Mnemo.Domain.Exams;

namespace Mnemo.Application.Exams;

/// <summary>A generated exam, kept in memory while the student answers it.</summary>
public sealed record Exam(int SubjectId, IReadOnlyList<ExamQuestion> Questions);

/// <param name="Options">The four choices of a multiple-choice question; empty for open questions.</param>
/// <param name="CorrectOptionIndex">Index into <paramref name="Options"/>; null for open questions.</param>
/// <param name="ExpectedAnswer">Key points of a good answer (open) or why the correct option is right (multiple choice).</param>
/// <param name="Source">The chunk the question was written from, for grading and citations.</param>
public sealed record ExamQuestion(
    int Number,
    QuestionType Type,
    string Text,
    IReadOnlyList<string> Options,
    int? CorrectOptionIndex,
    string ExpectedAnswer,
    RetrievedChunk Source);
