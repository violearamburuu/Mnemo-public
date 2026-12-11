namespace Mnemo.Infrastructure.Llm;

public sealed record LlmKeys(string GeminiApiKey = "", string GroqApiKey = "")
{
    public static readonly LlmKeys None = new();
}
