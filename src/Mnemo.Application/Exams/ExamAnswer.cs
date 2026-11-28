namespace Mnemo.Application.Exams;

/// <param name="Text">The written answer of an open question.</param>
/// <param name="SelectedOption">The chosen option index of a multiple-choice question.</param>
public sealed record ExamAnswer(int QuestionNumber, string? Text = null, int? SelectedOption = null);
