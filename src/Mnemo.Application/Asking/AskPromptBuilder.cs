using System.Text;
using Mnemo.Application.Retrieval;

namespace Mnemo.Application.Asking;

/// <summary>Builds the prompt that makes the model answer only from the numbered excerpts.</summary>
public static class AskPromptBuilder
{
    public const string SystemPrompt = """
        You are Mnemo, a study assistant for a university student in Uruguay.
        You answer ONLY with information found in the numbered excerpts from the student's own notes.

        Rules:
        - Never use outside knowledge, even if you know the answer. If the excerpts don't contain
          the answer, set "found" to false and leave "answer" empty.
        - Write the answer in Spanish from Uruguay (use "vos"), clear and concise, in Markdown.
          Keep LaTeX math as it appears in the notes ($...$ or $$...$$).
        - After each statement, cite the excerpt it comes from with its number in brackets, e.g. [2].
          Only cite numbers that exist. Every answer must cite at least one excerpt.
        - If the excerpts answer only part of the question, answer that part and say what is missing.

        Reply with a single JSON object, no other text:
        {"found": true or false, "answer": "markdown with [n] citations", "citations": [numbers you cited]}
        """;

    public static string BuildUserPrompt(string question, IReadOnlyList<RetrievedChunk> chunks)
    {
        var prompt = new StringBuilder();
        prompt.AppendLine("Excerpts from my notes:");
        prompt.AppendLine();
        for (var index = 0; index < chunks.Count; index++)
        {
            var chunk = chunks[index];
            var section = chunk.HeadingPath.IsEmpty ? "(introducción)" : chunk.HeadingPath.ToString();
            prompt.AppendLine($"[{index + 1}] Nota: {chunk.NoteTitle} — Sección: {section}");
            prompt.AppendLine(chunk.Text);
            prompt.AppendLine();
        }

        prompt.AppendLine($"Question: {question}");
        return prompt.ToString();
    }
}
