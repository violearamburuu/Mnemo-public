using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Mnemo.Infrastructure.Llm;
using Mnemo.Web.Components.Pages;

namespace Mnemo.Tests.Web;

public sealed class SettingsPageTests : IDisposable
{
    private readonly MnemoWebApplicationFactory _baseFactory = new();
    private readonly WebApplicationFactory<Program> _factory;

    public SettingsPageTests()
    {
        _factory = _baseFactory.WithWebHostBuilder(builder => builder.UseSetting(SettingsPage.KeysEditableSetting, "true"));
    }

    [Fact]
    public async Task Editable_ShowsBothKeysAndOnlyTheEndOfASavedKey()
    {
        using var client = _factory.CreateClient();
        _factory.Services.GetRequiredService<LlmKeyStore>().Save(new LlmKeys("gemini-secret-key-wxyz", ""));

        var html = await client.GetStringAsync("/configuracion");

        Assert.Contains("Gemini", html);
        Assert.Contains("Groq", html);
        Assert.Contains("…wxyz", html);
        Assert.Contains("Sin clave guardada.", html);
        Assert.Contains("Guardar y probar", html);
        Assert.DoesNotContain("gemini-secret-key", html);
        Assert.DoesNotContain("Este servidor ya tiene la IA configurada", html);
    }

    public void Dispose()
    {
        _factory.Dispose();
        _baseFactory.Dispose();
    }
}
