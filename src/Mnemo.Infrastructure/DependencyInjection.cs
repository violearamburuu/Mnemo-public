using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Mnemo.Application.Importing;
using Mnemo.Application.Retrieval;
using Mnemo.Infrastructure.Importing;
using Mnemo.Infrastructure.Persistence;
using Mnemo.Infrastructure.Search;

namespace Mnemo.Infrastructure;

public static class DependencyInjection
{
    public const string DatabaseFileName = "mnemo.db";

    /// <param name="dataDirectory">Folder that holds the SQLite database (the Docker data volume in production).</param>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string dataDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
        Directory.CreateDirectory(dataDirectory);
        var databasePath = Path.Combine(dataDirectory, DatabaseFileName);

        services.AddDbContext<MnemoDbContext>(options => options.UseSqlite($"Data Source={databasePath}"));
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<INotesImporter, NotesImporter>();
        services.AddScoped<IChunkRetriever, Fts5ChunkRetriever>();
        return services;
    }

    /// <summary>Creates or upgrades the database. Called once at startup.</summary>
    public static void ApplyDatabaseMigrations(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        scope.ServiceProvider.GetRequiredService<MnemoDbContext>().Database.Migrate();
    }
}
