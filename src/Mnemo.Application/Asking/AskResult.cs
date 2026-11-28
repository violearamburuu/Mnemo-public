using Mnemo.Application.Retrieval;

namespace Mnemo.Application.Asking;

public enum AskOutcome
{
    /// <summary>The notes answer the question; see <see cref="AskResult.Answer"/> and its citations.</summary>
    Answered,

    /// <summary>The notes of this subject don't contain the answer. Mnemo never invents one.</summary>
    NotInNotes,
}

/// <param name="Answer">Markdown in Spanish with [n] markers that refer to <see cref="Citations"/>.</param>
public sealed record AskResult(AskOutcome Outcome, string Answer, IReadOnlyList<Citation> Citations)
{
    public static AskResult NotInNotes { get; } = new(AskOutcome.NotInNotes, string.Empty, []);
}

/// <param name="Number">The [n] used in the answer text.</param>
public sealed record Citation(int Number, RetrievedChunk Chunk);
