namespace Mnemo.Application.Llm;

/// <summary>Where the LiteLLM gateway is and which task aliases Mnemo uses.</summary>
public sealed record LlmOptions
{
    public const string DefaultBaseUrl = "http://litellm:4000";

    public string BaseUrl { get; init; } = DefaultBaseUrl;

    /// <summary>Mnemo's own LiteLLM key (from LITELLM_API_KEY). Empty means LLM features are off.</summary>
    public string ApiKey { get; init; } = string.Empty;

    /// <summary>Alias for answering questions.</summary>
    public string AnswerModel { get; init; } = "mnemo-answer";

    /// <summary>Alias for generating and grading exams.</summary>
    public string ExamModel { get; init; } = "mnemo-exam";

    /// <summary>
    /// Longer than LiteLLM's own per-model timeouts (45–60 s), because the gateway may retry and
    /// then fall back to another provider before it answers.
    /// </summary>
    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(150);

    public string ModelFor(LlmTask task) => task switch
    {
        LlmTask.Answer => AnswerModel,
        LlmTask.Exam => ExamModel,
        _ => throw new ArgumentOutOfRangeException(nameof(task), task, "Unknown LLM task."),
    };

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ApiKey);
}
