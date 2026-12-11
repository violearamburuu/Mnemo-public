using Microsoft.Extensions.Configuration;

namespace Mnemo.Infrastructure.Llm;

public sealed record LlmPresets(LlmProviderOptions Gemini, LlmProviderOptions Groq)
{
    public const string SectionName = "Llm:Presets";

    public static LlmPresets Read(IConfiguration configuration) => new(
        configuration.GetSection($"{SectionName}:Gemini").Get<LlmProviderOptions>() ?? new LlmProviderOptions { Name = "Gemini" },
        configuration.GetSection($"{SectionName}:Groq").Get<LlmProviderOptions>() ?? new LlmProviderOptions { Name = "Groq" });
}
