using System.Text;
using Mnemo.Application.Retrieval;

namespace Mnemo.Application.Cards;

/// <summary>The prompt for writing quiz cards.</summary>
public static class CardPromptBuilder
{
    public const string SystemPrompt = """
        You write quiz cards (flashcards) for a university student in Uruguay, ONLY from the numbered
        excerpts of the student's own notes. Never ask about anything that is not in the slot's excerpt.

        Rules:
        - Write everything in Spanish from Uruguay (use "vos"). Keep LaTeX math as in the notes ($...$).
        - Write exactly one card per slot, in the order given, based only on that slot's excerpt.
        - "front": one short, specific question (one idea per card), answerable from memory.
          Prefer why/how/what-for questions and definitions of key concepts over trivia.
        - "back": the answer in 1-3 short sentences (or one formula with a line explaining it).
        - Each card must ask something different: never repeat a card listed under "Existing cards",
          and slots that share an excerpt must ask about different things.

        Reply with a single JSON object, no other text:
        {"cards": [{"number": 1, "front": "...", "back": "..."}]}
        """;

    /// <param name="existingFronts">Cards already written from each chunk, so the model doesn't repeat them.</param>
    public static string BuildPrompt(
        IReadOnlyList<RetrievedChunk> slots, IReadOnlyDictionary<int, IReadOnlyList<string>> existingFronts)
    {
        var prompt = new StringBuilder();
        for (var index = 0; index < slots.Count; index++)
        {
            var chunk = slots[index];
            var section = chunk.HeadingPath.IsEmpty ? "(introducción)" : chunk.HeadingPath.ToString();
            prompt.AppendLine($"Slot {index + 1}");
            prompt.AppendLine($"Excerpt (Nota: {chunk.NoteTitle} — Sección: {section}):");
            prompt.AppendLine(chunk.Text);
            if (existingFronts.TryGetValue(chunk.ChunkId, out var fronts) && fronts.Count > 0)
            {
                prompt.AppendLine("Existing cards from this excerpt (do not repeat):");
                foreach (var front in fronts)
                {
                    prompt.AppendLine($"- {front}");
                }
            }

            prompt.AppendLine();
        }

        prompt.AppendLine($"Write {slots.Count} cards, one per slot.");
        return prompt.ToString();
    }
}
