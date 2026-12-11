namespace Mnemo.Application.Llm;

/// <summary>What a request is for. Each provider maps a task to one of its models.</summary>
public enum LlmTask
{
    /// <summary>Answering questions from the notes.</summary>
    Answer,

    /// <summary>Writing and grading exams and quiz cards.</summary>
    Exam,
}
