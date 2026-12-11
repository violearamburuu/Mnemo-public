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

    public IReadOnlyList<string> Problems()
    {
        var problems = new List<string>();
        if (!Uri.TryCreate(BaseUrl, UriKind.Absolute, out var url) || url.Scheme is not ("http" or "https"))
        {
            problems.Add("BaseUrl must be an absolute http(s) URL.");
        }

        if (string.IsNullOrWhiteSpace(AnswerModel) || string.IsNullOrWhiteSpace(ExamModel))
        {
            problems.Add("AnswerModel and ExamModel are required.");
        }

        if (TimeoutSeconds <= 0)
        {
            problems.Add("TimeoutSeconds must be greater than 0.");
        }

        return problems;
    }

    // A provider without a key is left out on purpose (e.g. an optional second provider). One with a key but a
    // broken setup is left out too, and reported, so it can't stop the other providers from working.
    public static LlmProviderSetup ReadConfigured(IConfiguration configuration)
    {
        var withKey = (configuration.GetSection(SectionName).Get<List<LlmProviderOptions>>() ?? [])
            .Where(provider => provider.IsConfigured)
            .ToList();
        return new LlmProviderSetup(
            withKey.Where(provider => provider.Problems().Count == 0).ToList(),
            withKey.Where(provider => provider.Problems().Count > 0)
                .Select(provider => $"{provider.Name}: {string.Join(" ", provider.Problems())}")
                .ToList());
    }
}
