using Microsoft.Extensions.Configuration;
using Mnemo.Application.Llm;
using Mnemo.Infrastructure.Llm;

namespace Mnemo.Tests.Llm;

public class LlmProviderOptionsTests
{
    [Fact]
    public void ReadConfigured_KeepsTheOrderAndSkipsProvidersWithoutKey()
    {
        var configuration = Configuration(new()
        {
            ["Llm:Providers:0:Name"] = "Gemini",
            ["Llm:Providers:0:BaseUrl"] = "https://gemini.example/v1beta/openai",
            ["Llm:Providers:0:ApiKey"] = "gemini-key",
            ["Llm:Providers:0:AnswerModel"] = "gemini-answer",
            ["Llm:Providers:0:ExamModel"] = "gemini-exam",
            ["Llm:Providers:0:TimeoutSeconds"] = "60",
            ["Llm:Providers:1:Name"] = "Sin clave",
            ["Llm:Providers:1:ApiKey"] = "",
            ["Llm:Providers:2:Name"] = "Groq",
            ["Llm:Providers:2:BaseUrl"] = "https://groq.example/openai/v1",
            ["Llm:Providers:2:ApiKey"] = "groq-key",
            ["Llm:Providers:2:AnswerModel"] = "groq-model",
            ["Llm:Providers:2:ExamModel"] = "groq-model",
        });

        var setup = LlmProviderOptions.ReadConfigured(configuration);
        var providers = setup.Providers;

        Assert.Equal(["Gemini", "Groq"], providers.Select(p => p.Name));
        Assert.Equal(("gemini-answer", "gemini-exam"), (providers[0].ModelFor(LlmTask.Answer), providers[0].ModelFor(LlmTask.Exam)));
        Assert.Equal(60, providers[0].TimeoutSeconds);
        Assert.Equal(150, providers[1].TimeoutSeconds);
        Assert.Empty(setup.SkippedProviders);
    }

    [Theory]
    [InlineData("", "m", "m", "150", "BaseUrl")]
    [InlineData("/v1", "m", "m", "150", "BaseUrl")]
    [InlineData("ftp://llm.example", "m", "m", "150", "BaseUrl")]
    [InlineData("https://llm.example/v1", "", "m", "150", "AnswerModel")]
    [InlineData("https://llm.example/v1", "m", "", "150", "ExamModel")]
    [InlineData("https://llm.example/v1", "m", "m", "0", "TimeoutSeconds")]
    public void ReadConfigured_ProviderWithKeyButBrokenSetup_IsSkippedAndReported(
        string baseUrl, string answerModel, string examModel, string timeoutSeconds, string expectedProblem)
    {
        var configuration = Configuration(new()
        {
            ["Llm:Providers:0:Name"] = "Roto",
            ["Llm:Providers:0:BaseUrl"] = baseUrl,
            ["Llm:Providers:0:ApiKey"] = "key",
            ["Llm:Providers:0:AnswerModel"] = answerModel,
            ["Llm:Providers:0:ExamModel"] = examModel,
            ["Llm:Providers:0:TimeoutSeconds"] = timeoutSeconds,
        });

        var setup = LlmProviderOptions.ReadConfigured(configuration);

        Assert.Empty(setup.Providers);
        var skipped = Assert.Single(setup.SkippedProviders);
        Assert.StartsWith("Roto:", skipped);
        Assert.Contains(expectedProblem, skipped);
    }

    [Fact]
    public void ReadConfigured_WithoutSection_IsEmpty()
    {
        Assert.Empty(LlmProviderOptions.ReadConfigured(Configuration([])).Providers);
    }

    private static IConfiguration Configuration(Dictionary<string, string?> values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();
}
