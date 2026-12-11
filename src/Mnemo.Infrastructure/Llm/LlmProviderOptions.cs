using Mnemo.Application.Llm;
using Microsoft.Extensions.Configuration;

namespace Mnemo.Infrastructure.Llm;

/// <summary>
/// One OpenAI-compatible chat API: the LiteLLM gateway on the server, or a provider such as Gemini or Groq
/// called directly. Read from the "Llm:Providers" configuration list, in order of preference.
/// </summary>
public sealed record LlmProviderOptions
{
    public const string SectionName = "Llm:Providers";

    /// <summary>Shown in error messages and logs, e.g. "LiteLLM" or "Gemini".</summary>
    public string Name { get; init; } = "LLM";

    /// <summary>URL up to the API version, e.g. "http://litellm:4000/v1"; "chat/completions" is added to it.</summary>
    public string BaseUrl { get; init; } = string.Empty;

    /// <summary>Empty means this provider is skipped.</summary>
    public string ApiKey { get; init; } = string.Empty;

    public string AnswerModel { get; init; } = string.Empty;

    public string ExamModel { get; init; } = string.Empty;

    /// <summary>
    /// 150 s by default: longer than LiteLLM's own per-model timeouts (45–60 s), because the gateway may retry
    /// and then fall back to another provider before it answers.
    /// </summary>
    public int TimeoutSeconds { get; init; } = 150;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ApiKey);

    public string ModelFor(LlmTask task) => task switch
    {
        LlmTask.Answer => AnswerModel,
        LlmTask.Exam => ExamModel,
        _ => throw new ArgumentOutOfRangeException(nameof(task), task, "Unknown LLM task."),
    };

    /// <summary>The providers that have a key, in the configured order.</summary>
    public static IReadOnlyList<LlmProviderOptions> ReadConfigured(IConfiguration configuration) =>
        (configuration.GetSection(SectionName).Get<List<LlmProviderOptions>>() ?? [])
            .Where(provider => provider.IsConfigured)
            .ToList();
}
