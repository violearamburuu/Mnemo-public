using Mnemo.Infrastructure.Llm;

namespace Mnemo.Tests.Llm;

public sealed class LlmProviderCatalogTests : IDisposable
{
    private static readonly LlmPresets Presets = new(Preset("Gemini"), Preset("Groq"));

    private readonly string _directory = Path.Combine(Path.GetTempPath(), "mnemo-tests", Guid.NewGuid().ToString("N"));
    private readonly LlmKeyStore _keys;

    public LlmProviderCatalogTests()
    {
        _keys = new LlmKeyStore(Path.Combine(_directory, LlmKeyStore.FileName));
    }

    [Fact]
    public void Current_WithoutKeys_OnlyHasTheConfiguredProviders()
    {
        var catalog = CreateCatalog(Preset("LiteLLM") with { ApiKey = "server-key" });

        Assert.Equal(["LiteLLM"], catalog.Current().Select(p => p.Name));
    }

    [Fact]
    public void Current_PutsConfiguredProvidersFirst_ThenGemini_ThenGroq()
    {
        _keys.Save(new LlmKeys("gemini-key", "groq-key"));
        var catalog = CreateCatalog(Preset("LiteLLM") with { ApiKey = "server-key" });

        var providers = catalog.Current();

        Assert.Equal(["LiteLLM", "Gemini", "Groq"], providers.Select(p => p.Name));
        Assert.Equal(["server-key", "gemini-key", "groq-key"], providers.Select(p => p.ApiKey));
    }

    [Fact]
    public void Current_SeesKeysSavedAfterStartup()
    {
        var catalog = CreateCatalog();
        Assert.Empty(catalog.Current());

        _keys.Save(new LlmKeys("", "groq-key"));

        Assert.Equal(["Groq"], catalog.Current().Select(p => p.Name));
    }

    [Fact]
    public void Current_PresetWithBrokenSetup_IsLeftOut()
    {
        _keys.Save(new LlmKeys("gemini-key", ""));
        var catalog = new LlmProviderCatalog(new LlmProviderSetup([], []),
            new LlmPresets(Preset("Gemini") with { BaseUrl = "" }, Preset("Groq")), _keys);

        Assert.Empty(catalog.Current());
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private LlmProviderCatalog CreateCatalog(params LlmProviderOptions[] configured) =>
        new(new LlmProviderSetup(configured, []), Presets, _keys);

    private static LlmProviderOptions Preset(string name) => new()
    {
        Name = name,
        BaseUrl = $"https://{name.ToLowerInvariant()}.example/v1",
        AnswerModel = "answer",
        ExamModel = "exam",
    };
}
