namespace Mnemo.Infrastructure.Llm;

public sealed record LlmProviderSetup(IReadOnlyList<LlmProviderOptions> Providers, IReadOnlyList<string> SkippedProviders);
