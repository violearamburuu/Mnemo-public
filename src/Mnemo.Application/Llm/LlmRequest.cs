namespace Mnemo.Application.Llm;

/// <param name="Model">A LiteLLM task alias, e.g. "mnemo-answer".</param>
/// <param name="ExpectJson">Ask the model for a single JSON object (OpenAI "json_object" response format).</param>
/// <param name="PreviousAttempt">
/// When retrying after an invalid reply: the model's previous reply and what was wrong with it,
/// so it can correct itself.
/// </param>
public sealed record LlmRequest(
    string Model,
    string SystemPrompt,
    string UserPrompt,
    bool ExpectJson = false,
    double Temperature = LlmRequest.DefaultTemperature,
    LlmCorrection? PreviousAttempt = null)
{
    /// <summary>Low, because answers must stick to the notes.</summary>
    public const double DefaultTemperature = 0.2;
}

public sealed record LlmCorrection(string InvalidReply, string Problem);
