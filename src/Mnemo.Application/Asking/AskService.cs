using System.Text.RegularExpressions;
using Mnemo.Application.Llm;
using Mnemo.Application.Retrieval;
using Mnemo.Domain.Notes;

namespace Mnemo.Application.Asking;

/// <summary>
/// Answers a question from the notes of one subject: search → numbered excerpts → LLM → answer with citations.
/// Citations are mapped back to chunks in code, so an answer can never cite something that wasn't retrieved.
/// </summary>
public sealed partial class AskService(IChunkRetriever retriever, StructuredLlmCaller llm, LlmOptions options)
{
    public const int MaxQuestionLength = 1000;

    [GeneratedRegex(@"\[(\d+)\]")]
    private static partial Regex CitationMarker();

    /// <summary>A marker plus the spaces before it, so removing it leaves no gap ("inventado [7]." → "inventado.").</summary>
    [GeneratedRegex(@"[ \t]*\[(\d+)\]")]
    private static partial Regex CitationMarkerWithLeadingSpace();

    /// <exception cref="ArgumentException">The question is empty or too long.</exception>
    /// <exception cref="LlmException">The model failed or kept returning invalid replies.</exception>
    public async Task<AskResult> AskAsync(int subjectId, string question, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(question);
        question = question.Trim();
        if (question.Length > MaxQuestionLength)
        {
            throw new ArgumentException($"The question is longer than {MaxQuestionLength} characters.", nameof(question));
        }

        var sections = await retriever.SearchAsync(subjectId, question, cancellationToken: cancellationToken);
        if (sections.Count == 0)
        {
            return AskResult.NotInNotes; // nothing to ground an answer on: don't even ask the model
        }

        var outlines = await retriever.FindOutlinesAsync(subjectId, question, cancellationToken: cancellationToken);
        IReadOnlyList<RetrievedChunk> chunks = [.. sections, .. outlines.Where(o => o.Topics.Count >= 2).Select(ToExcerpt)];

        var request = new LlmRequest(options.AnswerModel, AskPromptBuilder.SystemPrompt,
            AskPromptBuilder.BuildUserPrompt(question, chunks));
        var reply = await llm.CompleteJsonAsync<AskReply>(request, r => Validate(r, chunks.Count), cancellationToken);

        return reply.Found ? ToAnsweredResult(reply, chunks) : AskResult.NotInNotes;
    }

    private static IReadOnlyList<string> Validate(AskReply reply, int chunkCount)
    {
        if (!reply.Found)
        {
            return [];
        }

        var problems = new List<string>();
        if (string.IsNullOrWhiteSpace(reply.Answer))
        {
            problems.Add("\"found\" is true but \"answer\" is empty.");
        }
        else if (CitedNumbers(reply).All(number => number < 1 || number > chunkCount))
        {
            problems.Add($"The answer must cite at least one excerpt between [1] and [{chunkCount}].");
        }

        return problems;
    }

    private static AskResult ToAnsweredResult(AskReply reply, IReadOnlyList<RetrievedChunk> chunks)
    {
        var validNumbers = CitedNumbers(reply)
            .Where(number => number >= 1 && number <= chunks.Count)
            .Distinct()
            .Order()
            .ToList();

        // Markers that point to no excerpt are removed rather than shown as broken links.
        var answer = CitationMarkerWithLeadingSpace().Replace(reply.Answer!, match =>
            int.TryParse(match.Groups[1].Value, out var number) && validNumbers.Contains(number)
                ? match.Value
                : string.Empty).Trim();

        var citations = validNumbers.Select(number => new Citation(number, chunks[number - 1])).ToList();
        return new AskResult(AskOutcome.Answered, answer, citations);
    }

    /// <summary>A note's list of topics, as one more numbered excerpt. Citing it links to the top of the note.</summary>
    private static RetrievedChunk ToExcerpt(NoteOutline outline) =>
        new(outline.FirstChunkId, outline.NoteId, outline.SubjectId, outline.NoteTitle,
            new HeadingPath([AskPromptBuilder.OutlineHeading]),
            "Temas de esta nota (solo los títulos, sin detalle):\n" + string.Join("\n", outline.Topics.Select(topic => $"- {topic}")));

    /// <summary>Numbers from the "citations" list plus any [n] markers in the text.</summary>
    private static IEnumerable<int> CitedNumbers(AskReply reply)
    {
        var inText = CitationMarker().Matches(reply.Answer ?? string.Empty)
            .Select(match => int.TryParse(match.Groups[1].Value, out var number) ? number : 0);
        return (reply.Citations ?? []).Concat(inText);
    }

    private sealed record AskReply(bool Found, string? Answer, int[]? Citations);
}
