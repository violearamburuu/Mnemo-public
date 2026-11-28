using System.Text.Json;

namespace Mnemo.Application.Llm;

/// <summary>
/// Asks the model for JSON, parses it into <typeparamref name="T"/> and validates it.
/// Free-tier models sometimes return broken or incomplete JSON, so an invalid reply gets
/// <b>one</b> retry that tells the model what was wrong; a second invalid reply is an error.
/// </summary>
public sealed class StructuredLlmCaller(ILlmClient client)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true,
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
    };

    /// <param name="validate">Returns the problems found; an empty list means the reply is usable.</param>
    public async Task<T> CompleteJsonAsync<T>(
        LlmRequest request, Func<T, IReadOnlyList<string>> validate, CancellationToken cancellationToken = default)
        where T : class
    {
        var jsonRequest = request with { ExpectJson = true };
        var reply = await client.CompleteAsync(jsonRequest, cancellationToken);
        var (result, problem) = TryParse(reply, validate);
        if (result is not null)
        {
            return result;
        }

        var retry = jsonRequest with { PreviousAttempt = new LlmCorrection(reply, problem!) };
        var secondReply = await client.CompleteAsync(retry, cancellationToken);
        (result, problem) = TryParse(secondReply, validate);
        return result ?? throw new LlmException(LlmErrorKind.InvalidResponse,
            $"The model returned an invalid reply twice. Last problem: {problem}");
    }

    private static (T? Result, string? Problem) TryParse<T>(string reply, Func<T, IReadOnlyList<string>> validate)
        where T : class
    {
        T? parsed;
        try
        {
            parsed = JsonSerializer.Deserialize<T>(LatexJsonRepair.Repair(ExtractJsonObject(reply)), JsonOptions);
        }
        catch (JsonException exception)
        {
            return (null, $"The reply is not valid JSON ({exception.Message}).");
        }

        if (parsed is null)
        {
            return (null, "The reply is empty or null.");
        }

        var problems = validate(parsed);
        return problems.Count == 0 ? (parsed, null) : (null, string.Join(" ", problems));
    }

    /// <summary>Models sometimes wrap JSON in ```json fences or add a sentence around it.</summary>
    private static string ExtractJsonObject(string reply)
    {
        var start = reply.IndexOf('{');
        var end = reply.LastIndexOf('}');
        return start >= 0 && end > start ? reply[start..(end + 1)] : reply;
    }
}
