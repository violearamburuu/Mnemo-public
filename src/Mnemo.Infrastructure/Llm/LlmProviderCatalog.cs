namespace Mnemo.Infrastructure.Llm;

public sealed class LlmProviderCatalog(LlmProviderSetup configured, LlmPresets presets, LlmKeyStore keyStore)
{
    public IReadOnlyList<LlmProviderOptions> ConfiguredProviders => configured.Providers;

    // Read on every request, so keys saved in the app work without a restart. Providers set by the server's
    // configuration come first: on a server with LiteLLM it stays primary and app keys only back it up.
    public IReadOnlyList<LlmProviderOptions> Current()
    {
        var keys = keyStore.Load();
        var fromApp = new[]
        {
            presets.Gemini with { ApiKey = keys.GeminiApiKey },
            presets.Groq with { ApiKey = keys.GroqApiKey },
        };
        return configured.Providers
            .Concat(fromApp.Where(provider => provider.IsConfigured && provider.Problems().Count == 0))
            .ToList();
    }
}
