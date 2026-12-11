namespace Mnemo.Application.Llm;

public enum LlmErrorKind
{
    /// <summary>No provider has an API key.</summary>
    NotConfigured,

    /// <summary>401: the key is wrong.</summary>
    Unauthorized,

    /// <summary>403: the key isn't allowed to use this alias.</summary>
    Forbidden,

    /// <summary>429: rate limit or free-tier quota reached, even after retries and fallbacks.</summary>
    RateLimited,

    /// <summary>5xx or connection failure: the provider (or every provider behind the gateway) is down.</summary>
    Unavailable,

    Timeout,

    /// <summary>The reply was empty, unreadable, or failed validation even after a retry.</summary>
    InvalidResponse,
}

public sealed class LlmException(
    LlmErrorKind kind, string message, Exception? innerException = null, TimeSpan? retryAfter = null)
    : Exception(message, innerException)
{
    public LlmErrorKind Kind { get; } = kind;

    /// <summary>How long the provider asked to wait (Retry-After header), when it said so.</summary>
    public TimeSpan? RetryAfter { get; } = retryAfter;
}
