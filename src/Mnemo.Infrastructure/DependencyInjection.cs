using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Mnemo.Application.Browsing;
using Mnemo.Application.Cards;
using Mnemo.Application.Exams;
using Mnemo.Application.Importing;
using Mnemo.Application.Llm;
using Mnemo.Application.Retrieval;
using Mnemo.Infrastructure.Importing;
using Mnemo.Infrastructure.Llm;
using Mnemo.Infrastructure.Persistence;
using Mnemo.Infrastructure.Search;

namespace Mnemo.Infrastructure;

public static class DependencyInjection
{
    public const string DatabaseFileName = "mnemo.db";
    public const string LiteLlmBaseUrlKey = "LITELLM_BASE_URL";
    public const string LiteLlmApiKeyKey = "LITELLM_API_KEY";

    /// <param name="configuration">Reads LITELLM_BASE_URL and LITELLM_API_KEY (environment variables in Docker).</param>
    /// <param name="dataDirectory">Folder that holds the SQLite database (the Docker data volume in production).</param>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, IConfiguration configuration, string dataDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
        Directory.CreateDirectory(dataDirectory);
        var databasePath = Path.Combine(dataDirectory, DatabaseFileName);

        services.AddDbContext<MnemoDbContext>(options => options.UseSqlite($"Data Source={databasePath}"));
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<INotesImporter, NotesImporter>();
        services.AddScoped<IChunkRetriever, Fts5ChunkRetriever>();
        services.AddScoped<IChunkCatalog, EfChunkCatalog>();
        services.AddScoped<INotesCatalog, EfNotesCatalog>();
        services.AddScoped<IExamAttemptStore, EfExamAttemptStore>();
        services.AddScoped<ICardStore, EfCardStore>();
        AddLlmClient(services, configuration);
        return services;
    }

    /// <summary>Creates or upgrades the database. Called once at startup.</summary>
    public static void ApplyDatabaseMigrations(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        scope.ServiceProvider.GetRequiredService<MnemoDbContext>().Database.Migrate();
    }

    private static void AddLlmClient(IServiceCollection services, IConfiguration configuration)
    {
        var options = new LlmOptions
        {
            BaseUrl = configuration[LiteLlmBaseUrlKey] ?? LlmOptions.DefaultBaseUrl,
            ApiKey = configuration[LiteLlmApiKeyKey] ?? string.Empty,
        };
        services.AddSingleton(options);
        services.AddHttpClient<ILlmClient, LiteLlmClient>(client =>
        {
            // A trailing slash makes relative paths like "v1/chat/completions" append instead of replace.
            client.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
            client.Timeout = options.Timeout;
        });
    }
}
