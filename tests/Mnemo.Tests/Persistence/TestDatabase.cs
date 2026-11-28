using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Mnemo.Infrastructure.Persistence;

namespace Mnemo.Tests.Persistence;

/// <summary>
/// A migrated SQLite database in a temporary file. FTS5 needs real SQLite, so tests don't use
/// the EF in-memory provider. Deleted on dispose.
/// </summary>
public sealed class TestDatabase : IDisposable
{
    private readonly string _directory;

    public TestDatabase()
    {
        _directory = Path.Combine(Path.GetTempPath(), "mnemo-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
        ConnectionString = $"Data Source={Path.Combine(_directory, "test.db")}";

        using var context = CreateContext();
        context.Database.Migrate();
    }

    public string ConnectionString { get; }

    /// <summary>A fresh context each time, so tests read what was really saved.</summary>
    public MnemoDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<MnemoDbContext>().UseSqlite(ConnectionString).Options);

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        try
        {
            Directory.Delete(_directory, recursive: true);
        }
        catch (IOException)
        {
            // A leftover temp file is harmless; don't fail the test run over it.
        }
    }
}
