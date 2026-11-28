namespace Mnemo.Application.Exams;

/// <summary>The chosen subject (or note) has no chunks to write questions from.</summary>
public sealed class NoNotesForExamException(int subjectId, int? noteId)
    : Exception($"Subject {subjectId}{(noteId is null ? string.Empty : $", note {noteId}")} has no notes to build an exam from.");
