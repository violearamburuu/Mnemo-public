namespace Mnemo.Application.Llm;

/// <summary>
/// A chat-completion model behind the LiteLLM gateway. Prompt in, text out.
/// The app never calls a provider directly and never names a provider model: only task aliases.
/// </summary>
public interface ILlmClient
{
    /// <exception cref="LlmException">The gateway refused, failed, timed out or returned no content.</exception>
    Task<string> CompleteAsync(LlmRequest request, CancellationToken cancellationToken = default);
}
