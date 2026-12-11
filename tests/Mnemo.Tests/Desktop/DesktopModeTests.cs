using Microsoft.Extensions.Configuration;
using Mnemo.Web.Desktop;

namespace Mnemo.Tests.Desktop;

public class DesktopModeTests
{
    [Theory]
    [InlineData("true", true)]
    [InlineData("false", false)]
    [InlineData(null, false)]
    public void IsOn_ReadsTheDesktopSetting(string? value, bool expected)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [DesktopMode.Setting] = value })
            .Build();

        Assert.Equal(expected, DesktopMode.IsOn(configuration));
    }

    [Fact]
    public void DefaultFolder_IsInsideTheUsersLocalAppData()
    {
        var expected = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Mnemo", "data");

        Assert.Equal(expected, DesktopMode.DefaultFolder("data"));
    }

    [Fact]
    public void TryClaimSingleInstance_SecondClaimWhileTheFirstIsHeld_IsNull()
    {
        using var first = DesktopMode.TryClaimSingleInstance();
        Assert.NotNull(first);

        Assert.Null(DesktopMode.TryClaimSingleInstance());
    }

    [Fact]
    public void Url_IsLoopbackOnly()
    {
        Assert.Equal("localhost", new Uri(DesktopMode.Url).Host);
    }
}
