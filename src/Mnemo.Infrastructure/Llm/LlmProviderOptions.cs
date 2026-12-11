using Mnemo.Application.Llm;
using Microsoft.Extensions.Configuration;

namespace Mnemo.Infrastructure.Llm;

public sealed record LlmProviderOptions
{
    public const string SectionName = "Llm:Providers";

    public string Name { get; init; } = "LLM";

    public string BaseUrl { get; init; } = string.Empty;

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

    public static IReadOnlyList<LlmProviderOptions> ReadConfigured(IConfiguration configuration) =>
        (configuration.GetSection(SectionName).Get<List<LlmProviderOptions>>() ?? [])
            .Where(provider => provider.IsConfigured)
            .ToList();
}
