using Mnemo.Application.Llm;

namespace Mnemo.Infrastructure.Llm;

public sealed class LlmKeyTester(IHttpClientFactory httpClients)
{
    public async Task<LlmErrorKind?> FindProblemAsync(LlmProviderOptions provider, CancellationToken cancellationToken = default)
    {
        if (provider.Problems().Count > 0)
        {
            return LlmErrorKind.Misconfigured;
        }

        try
        {
            var client = new OpenAiCompatibleLlmClient(LlmHttpClient.Create(httpClients, provider), provider);
            await client.CompleteAsync(new LlmRequest(LlmTask.Answer, "Reply with one word.", "Say ok."), cancellationToken);
            return null;
        }
        catch (LlmException exception)
        {
            return exception.Kind;
        }
    }
}
