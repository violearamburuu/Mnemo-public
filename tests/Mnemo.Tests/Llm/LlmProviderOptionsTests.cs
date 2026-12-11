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
            ["Llm:Providers:2:ApiKey"] = "groq-key",
        });

        var providers = LlmProviderOptions.ReadConfigured(configuration);

        Assert.Equal(["Gemini", "Groq"], providers.Select(p => p.Name));
        Assert.Equal(("gemini-answer", "gemini-exam"), (providers[0].ModelFor(LlmTask.Answer), providers[0].ModelFor(LlmTask.Exam)));
        Assert.Equal(60, providers[0].TimeoutSeconds);
        Assert.Equal(150, providers[1].TimeoutSeconds);
    }

    [Fact]
    public void ReadConfigured_WithoutSection_IsEmpty()
    {
        Assert.Empty(LlmProviderOptions.ReadConfigured(Configuration([])));
    }

    private static IConfiguration Configuration(Dictionary<string, string?> values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();
}
