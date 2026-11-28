using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace Mnemo.Tests.Web;

/// <summary>Starts the real app with its data folder (database, keys) in a temporary directory.</summary>
public sealed class MnemoWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _dataDirectory =
        Path.Combine(Path.GetTempPath(), "mnemo-tests", Guid.NewGuid().ToString("N"));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Mnemo:DataDirectory", _dataDirectory);
    }

    public string DataDirectory => _dataDirectory;

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        SqliteConnection.ClearAllPools();
        try
        {
            Directory.Delete(_dataDirectory, recursive: true);
        }
        catch (IOException)
        {
            // Missing or locked: a leftover temp folder is harmless.
        }
    }
}
