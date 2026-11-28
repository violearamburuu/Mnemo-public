using System.Text.Json;
using System.Text.RegularExpressions;
using Mnemo.Application.Llm;
using Mnemo.Application.Retrieval;
using Mnemo.Domain.Notes;

namespace Mnemo.Tests.Exams;

internal static partial class ExamTestData
{
    public const int SubjectId = 4;

    public static RetrievedChunk Chunk(int id, int noteId = 1, string topic = "Tema", int length = 300) =>
        new(id, noteId, SubjectId, $"Nota {noteId}", new HeadingPath([topic, $"Sección {id}"]), new string('x', length));

    [GeneratedRegex(@"Slot (\d+) — type: (\w+)")]
    private static partial Regex SlotLine();

    /// <summary>The slot types the generator asked for, read back from its prompt.</summary>
    public static List<string> SlotTypes(LlmRequest request) =>
        SlotLine().Matches(request.UserPrompt).Select(match => match.Groups[2].Value).ToList();

    /// <summary>A valid model reply for whatever slots the prompt asked for. Option "A" is always correct.</summary>
    public static string ValidExamReply(LlmRequest request) =>
        JsonSerializer.Serialize(new
        {
            questions = SlotTypes(request).Select((type, index) => type == "open"
                ? (object)new { number = index + 1, type, question = $"Pregunta abierta {index + 1}", options = Array.Empty<string>(),
                    correct_option = (int?)null, expected_answer = "Puntos clave" }
                : new { number = index + 1, type, question = $"Pregunta múltiple {index + 1}", options = new[] { "A", "B", "C", "D" },
                    correct_option = 0, explanation = "Porque A." }),
        });
}
