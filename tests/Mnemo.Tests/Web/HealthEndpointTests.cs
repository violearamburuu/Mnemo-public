using System.Net;
using Mnemo.Infrastructure;

namespace Mnemo.Tests.Web;

public class HealthEndpointTests : IClassFixture<MnemoWebApplicationFactory>
{
    private readonly MnemoWebApplicationFactory _factory;

    public HealthEndpointTests(MnemoWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task HealthEndpoint_ReturnsHealthy()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task HomePage_RendersInSpanish()
    {
        var client = _factory.CreateClient();

        var html = await client.GetStringAsync("/");

        Assert.Contains("lang=\"es-UY\"", html);
        Assert.Contains("Mnemo", html);
    }

    [Fact]
    public void Startup_CreatesTheDatabaseInTheConfiguredDataDirectory()
    {
        _ = _factory.CreateClient();

        Assert.True(File.Exists(Path.Combine(_factory.DataDirectory, DependencyInjection.DatabaseFileName)));
    }
}
