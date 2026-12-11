using Microsoft.Extensions.Logging;
using Mnemo.Application.Llm;

namespace Mnemo.Infrastructure.Llm;

/// <summary>
/// Tries each provider in order and moves to the next one when a provider is rate limited, down or too slow.
/// The rest of the app sees a single <see cref="ILlmClient"/>. Without LiteLLM this replaces its fallbacks.
/// </summary>
public sealed class FallbackLlmClient(
    IReadOnlyList<ILlmClient> providers,
    ILogger<FallbackLlmClient> logger,
    Func<TimeSpan, CancellationToken, Task>? delay = null) : ILlmClient
{
    /// <summary>A 429 is retried once on the same provider when it asks to wait at most this long.</summary>
    public static readonly TimeSpan MaxRetryWait = TimeSpan.FromSeconds(20);

    /// <summary>Wait before that retry when the provider doesn't say how long.</summary>
    public static readonly TimeSpan DefaultRetryWait = TimeSpan.FromSeconds(2);

    private readonly Func<TimeSpan, CancellationToken, Task> _delay = delay ?? Task.Delay;

    public async Task<string> CompleteAsync(LlmRequest request, CancellationToken cancellationToken = default)
    {
        if (providers.Count == 0)
        {
            throw new LlmException(LlmErrorKind.NotConfigured, "No LLM provider has an API key.");
        }

        LlmException? lastFailure = null;
        foreach (var provider in providers)
        {
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    return await provider.CompleteAsync(request, cancellationToken);
                }
                catch (LlmException exception) when (IsTemporary(exception.Kind))
                {
                    lastFailure = exception;
                    if (attempt == 1 && RetryWait(exception) is { } wait)
                    {
                        await _delay(wait, cancellationToken);
                        continue;
                    }

                    logger.LogWarning("LLM provider failed, trying the next one: {Message}", exception.Message);
                    break;
                }
            }
        }

        throw lastFailure!;
    }

    // Wrong keys and bad requests are not temporary: falling back would hide a setup problem.
    private static bool IsTemporary(LlmErrorKind kind) =>
        kind is LlmErrorKind.RateLimited or LlmErrorKind.Unavailable or LlmErrorKind.Timeout;

    private static TimeSpan? RetryWait(LlmException exception)
    {
        if (exception.Kind != LlmErrorKind.RateLimited)
        {
            return null;
        }

        var wait = exception.RetryAfter ?? DefaultRetryWait;
        return wait <= MaxRetryWait ? wait : null;
    }
}
