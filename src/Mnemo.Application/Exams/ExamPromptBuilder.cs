using System.Text;
using Mnemo.Application.Retrieval;
using Mnemo.Domain.Exams;

namespace Mnemo.Application.Exams;

/// <summary>Prompts for writing exam questions and for grading open answers.</summary>
public static class ExamPromptBuilder
{
    public const string MultipleChoiceType = "multiple_choice";
    public const string OpenType = "open";
    public const int OptionCount = 4;

    public const string GenerationSystemPrompt = """
        You are an exam writer for a university student in Uruguay. You write questions ONLY about the
        content of the numbered excerpts from the student's own notes. Never test anything that is not
        in the excerpt the question is based on.

        Rules:
        - Write everything in Spanish from Uruguay (use "vos"). Keep LaTeX math as in the notes.
        - Write exactly one question per slot, in the order given, based only on that slot's excerpt,
          with exactly the type the slot asks for.
        - Test understanding (why, how, compare, apply), not trivia like exact wording.
        - multiple_choice: exactly 4 options, one clearly correct, three plausible but wrong.
          No "all of the above" / "none of the above". "correct_option" is the 0-based index of the
          correct option. "explanation" says briefly why it is correct, based on the excerpt.
        - open: answerable in 2-5 sentences. "expected_answer" lists the key points a complete answer
          must mention, based on the excerpt.

        Reply with a single JSON object, no other text:
        {"questions": [{"number": 1, "type": "multiple_choice" or "open", "question": "...",
          "options": ["...", "...", "...", "..."], "correct_option": 0, "explanation": "...",
          "expected_answer": "..."}]}
        For open questions, use "options": [] and "correct_option": null.
        """;

    public static string BuildGenerationPrompt(IReadOnlyList<(RetrievedChunk Chunk, QuestionType Type)> slots)
    {
        var prompt = new StringBuilder();
        for (var index = 0; index < slots.Count; index++)
        {
            var (chunk, type) = slots[index];
            prompt.AppendLine($"Slot {index + 1} — type: {ToJsonType(type)}");
            AppendExcerpt(prompt, chunk);
        }

        prompt.AppendLine($"Write {slots.Count} questions, one per slot.");
        return prompt.ToString();
    }

    public const string GradingSystemPrompt = """
        You grade a university student's answers to open exam questions. Grade each answer ONLY
        against its excerpt from the student's notes and the expected key points. Do not reward or
        penalize anything based on outside knowledge.

        For each answer give:
        - "score": 0 to 100 (how much of the expected content is correct and present).
        - "verdict": "correct" (score 80+), "partial" (40-79) or "incorrect" (below 40).
        - "feedback": 1-3 sentences in Spanish from Uruguay (use "vos"): what was right or wrong.
        - "missing": what a complete answer should have added, or "" if nothing.
        Be fair: accept answers in the student's own words; a wrong statement lowers the score.

        Reply with a single JSON object, no other text:
        {"grades": [{"number": 1, "score": 0, "verdict": "correct", "feedback": "...", "missing": "..."}]}
        """;

    public static string BuildGradingPrompt(IReadOnlyList<(ExamQuestion Question, string Answer)> answers)
    {
        var prompt = new StringBuilder();
        foreach (var (question, answer) in answers)
        {
            prompt.AppendLine($"Question {question.Number}: {question.Text}");
            prompt.AppendLine($"Expected key points: {question.ExpectedAnswer}");
            AppendExcerpt(prompt, question.Source);
            prompt.AppendLine($"Student's answer: {answer}");
            prompt.AppendLine();
        }

        prompt.AppendLine($"Grade these {answers.Count} answers, using the same question numbers.");
        return prompt.ToString();
    }

    public static string ToJsonType(QuestionType type) =>
        type == QuestionType.MultipleChoice ? MultipleChoiceType : OpenType;

    private static void AppendExcerpt(StringBuilder prompt, RetrievedChunk chunk)
    {
        var section = chunk.HeadingPath.IsEmpty ? "(introducción)" : chunk.HeadingPath.ToString();
        prompt.AppendLine($"Excerpt (Nota: {chunk.NoteTitle} — Sección: {section}):");
        prompt.AppendLine(chunk.Text);
        prompt.AppendLine();
    }
}
