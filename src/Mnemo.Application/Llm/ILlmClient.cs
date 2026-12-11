namespace Mnemo.Application.Llm;

/// <summary>
/// A chat-completion model behind the LiteLLM gateway. Prompt in, text out.
/// The app never names a provider model: it asks for a task and the provider picks the model.
/// </summary>
public interface ILlmClient
{
    /// <exception cref="LlmException">The gateway refused, failed, timed out or returned no content.</exception>
    Task<string> CompleteAsync(LlmRequest request, CancellationToken cancellationToken = default);
}
