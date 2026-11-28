namespace Mnemo.Application.Llm;

public enum LlmErrorKind
{
    /// <summary>No API key configured (LITELLM_API_KEY).</summary>
    NotConfigured,

    /// <summary>401: the key is wrong.</summary>
    Unauthorized,

    /// <summary>403: the key isn't allowed to use this alias.</summary>
    Forbidden,

    /// <summary>429: rate limit or free-tier quota reached, even after LiteLLM's retries and fallbacks.</summary>
    RateLimited,

    /// <summary>5xx or connection failure: the gateway or every provider behind it is down.</summary>
    Unavailable,

    Timeout,

    /// <summary>The reply was empty, unreadable, or failed validation even after a retry.</summary>
    InvalidResponse,
}

public sealed class LlmException(LlmErrorKind kind, string message, Exception? innerException = null)
    : Exception(message, innerException)
{
    public LlmErrorKind Kind { get; } = kind;
}
