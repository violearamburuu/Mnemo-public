using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Mnemo.Application.Llm;

namespace Mnemo.Infrastructure.Llm;

/// <summary>Calls one provider's OpenAI-compatible endpoint POST {BaseUrl}/chat/completions.</summary>
public sealed class OpenAiCompatibleLlmClient(HttpClient httpClient, LlmProviderOptions options) : ILlmClient
{
    private const string CompletionsPath = "chat/completions";
    private const string CorrectionInstruction =
        "Your previous reply could not be used: {0} Reply again with only the corrected JSON object.";

    public async Task<string> CompleteAsync(LlmRequest request, CancellationToken cancellationToken = default)
    {
        if (!options.IsConfigured)
        {
            throw new LlmException(LlmErrorKind.NotConfigured, $"{options.Name} has no API key.");
        }

        using var message = new HttpRequestMessage(HttpMethod.Post, CompletionsPath)
        {
            Content = JsonContent.Create(ToChatRequest(request)),
        };
        message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiKey);

        using var response = await SendAsync(message, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw await ToExceptionAsync(response, cancellationToken);
        }

        return await ReadContentAsync(response, cancellationToken);
    }

    private async Task<HttpResponseMessage> SendAsync(HttpRequestMessage message, CancellationToken cancellationToken)
    {
        try
        {
            return await httpClient.SendAsync(message, cancellationToken);
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new LlmException(LlmErrorKind.Timeout, $"No reply from {options.Name} within {httpClient.Timeout.TotalSeconds:0} s.", exception);
        }
        catch (HttpRequestException exception)
        {
            throw new LlmException(LlmErrorKind.Unavailable, $"Could not reach {options.Name}: {exception.Message}", exception);
        }
    }

    private ChatRequest ToChatRequest(LlmRequest request)
    {
        var messages = new List<ChatMessage>
        {
            new("system", request.SystemPrompt),
            new("user", request.UserPrompt),
        };
        if (request.PreviousAttempt is { } previous)
        {
            messages.Add(new ChatMessage("assistant", previous.InvalidReply));
            messages.Add(new ChatMessage("user", string.Format(CorrectionInstruction, previous.Problem)));
        }

        return new ChatRequest(
            options.ModelFor(request.Task),
            messages,
            request.Temperature,
            request.ExpectJson ? new ResponseFormat("json_object") : null);
    }

    private async Task<LlmException> ToExceptionAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        var detail = body.Length > 300 ? body[..300] : body;
        var kind = response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => LlmErrorKind.Unauthorized,
            HttpStatusCode.Forbidden => LlmErrorKind.Forbidden,
            HttpStatusCode.TooManyRequests => LlmErrorKind.RateLimited,
            HttpStatusCode.RequestTimeout or HttpStatusCode.GatewayTimeout => LlmErrorKind.Timeout,
            _ when (int)response.StatusCode >= 500 => LlmErrorKind.Unavailable,
            _ => LlmErrorKind.InvalidResponse,
        };
        return new LlmException(kind, $"{options.Name} returned {(int)response.StatusCode}: {detail}", retryAfter: RetryAfter(response));
    }

    private static TimeSpan? RetryAfter(HttpResponseMessage response) =>
        response.Headers.RetryAfter switch
        {
            { Delta: { } delta } => delta,
            { Date: { } date } => date - DateTimeOffset.UtcNow,
            _ => null,
        };

    private async Task<string> ReadContentAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        ChatResponse? chat;
        try
        {
            chat = await response.Content.ReadFromJsonAsync<ChatResponse>(cancellationToken);
        }
        catch (JsonException exception)
        {
            throw new LlmException(LlmErrorKind.InvalidResponse, $"{options.Name} returned a body that is not a chat completion.", exception);
        }

        var content = chat?.Choices?.FirstOrDefault()?.Message?.Content;
        if (string.IsNullOrWhiteSpace(content))
        {
            throw new LlmException(LlmErrorKind.InvalidResponse, "The model returned an empty reply.");
        }

        return content;
    }

    private sealed record ChatRequest(
        [property: JsonPropertyName("model")] string Model,
        [property: JsonPropertyName("messages")] IReadOnlyList<ChatMessage> Messages,
        [property: JsonPropertyName("temperature")] double Temperature,
        [property: JsonPropertyName("response_format"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        ResponseFormat? ResponseFormat);

    private sealed record ChatMessage(
        [property: JsonPropertyName("role")] string Role,
        [property: JsonPropertyName("content")] string Content);

    private sealed record ResponseFormat([property: JsonPropertyName("type")] string Type);

    private sealed record ChatResponse([property: JsonPropertyName("choices")] IReadOnlyList<ChatChoice>? Choices);

    private sealed record ChatChoice([property: JsonPropertyName("message")] ChatMessage? Message);
}
