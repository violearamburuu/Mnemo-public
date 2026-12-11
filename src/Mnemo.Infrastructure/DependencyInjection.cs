using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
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

    /// <param name="configuration">Reads the LLM providers from "Llm:Providers" (environment variables in Docker).</param>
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
        // No provider with a key: the client fails with NotConfigured and the app still runs without AI.
        var setup = LlmProviderOptions.ReadConfigured(configuration);
        var providers = setup.Providers;
        services.AddSingleton(setup);
        services.AddHttpClient();
        for (var index = 0; index < providers.Count; index++)
        {
            var provider = providers[index];
            services.AddHttpClient(HttpClientName(index), client =>
            {
                // A trailing slash makes relative paths like "chat/completions" append instead of replace.
                client.BaseAddress = new Uri(provider.BaseUrl.TrimEnd('/') + "/");
                client.Timeout = TimeSpan.FromSeconds(provider.TimeoutSeconds);
            });
        }

        services.AddTransient<ILlmClient>(serviceProvider =>
        {
            var httpClients = serviceProvider.GetRequiredService<IHttpClientFactory>();
            var clients = providers
                .Select((provider, index) =>
                    (ILlmClient)new OpenAiCompatibleLlmClient(httpClients.CreateClient(HttpClientName(index)), provider))
                .ToList();
            return new FallbackLlmClient(clients, serviceProvider.GetRequiredService<ILogger<FallbackLlmClient>>());
        });
    }

    private static string HttpClientName(int providerIndex) => $"llm-provider-{providerIndex}";
}
