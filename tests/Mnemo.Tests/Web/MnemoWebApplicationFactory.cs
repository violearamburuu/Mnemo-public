using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Mnemo.Application.Importing;

namespace Mnemo.Tests.Web;

/// <summary>Starts the real app with its data folder (database, keys) in a temporary directory.</summary>
public sealed class MnemoWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _dataDirectory =
        Path.Combine(Path.GetTempPath(), "mnemo-tests", Guid.NewGuid().ToString("N"));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Not "Development": that would import sample-notes in the background while tests run.
        builder.UseEnvironment("Testing");
        builder.UseSetting("Mnemo:DataDirectory", _dataDirectory);
        builder.UseSetting("Mnemo:NotesDirectory", Path.Combine(_dataDirectory, "notes"));
    }

    public string DataDirectory => _dataDirectory;

    /// <summary>Imports notes the way the app does, so page tests have something to show.</summary>
    public async Task ImportNotesAsync(string notesDirectory)
    {
        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<INotesImporter>().ImportAsync(notesDirectory);
    }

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
