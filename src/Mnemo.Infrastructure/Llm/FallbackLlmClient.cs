using Microsoft.Extensions.Logging;
using Mnemo.Application.Llm;

namespace Mnemo.Infrastructure.Llm;

public sealed class FallbackLlmClient(
    IReadOnlyList<ILlmClient> providers,
    ILogger<FallbackLlmClient> logger,
    Func<TimeSpan, CancellationToken, Task>? delay = null) : ILlmClient
{
    public static readonly TimeSpan MaxRetryWait = TimeSpan.FromSeconds(20);

    public static readonly TimeSpan DefaultRetryWait = TimeSpan.FromSeconds(2);

    private readonly Func<TimeSpan, CancellationToken, Task> _delay = delay ?? Task.Delay;

    public async Task<string> CompleteAsync(LlmRequest request, CancellationToken cancellationToken = default)
    {
        if (providers.Count == 0)
        {
            throw new LlmException(LlmErrorKind.NotConfigured, "No LLM provider has an API key.");
        }

        // Every failure moves on, setup errors (wrong key, unknown model) included: one broken provider must not
        // block the others. Each failure is logged; a broken key shows up when testing it in the settings.
        LlmException? lastFailure = null;
        foreach (var provider in providers)
        {
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    return await provider.CompleteAsync(request, cancellationToken);
                }
                catch (LlmException exception)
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

    private static TimeSpan? RetryWait(LlmException exception)
    {
        if (exception.Kind != LlmErrorKind.RateLimited)
        {
            return null;
        }

        // A Retry-After date already in the past (clock skew, slow reply) gives a negative wait, which Task.Delay rejects.
        var wait = TimeSpan.FromTicks(Math.Max(0, (exception.RetryAfter ?? DefaultRetryWait).Ticks));
        return wait <= MaxRetryWait ? wait : null;
    }
}
