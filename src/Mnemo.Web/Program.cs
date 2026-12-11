using System.Globalization;
using Microsoft.AspNetCore.DataProtection;
using Mnemo.Application;
using Mnemo.Infrastructure;
using Mnemo.Infrastructure.Llm;
using Mnemo.Web.Components;
using Mnemo.Web.Importing;
using Mnemo.Web.Rendering;
using Mnemo.Web.Services;

// Spanish (Uruguay) for sorting, dates and numbers, whatever the server's locale is.
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = new CultureInfo("es-UY");

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddHealthChecks();

// Persist data protection keys (antiforgery, circuit state) in the data volume,
// so open pages keep working after the container restarts.
var dataDirectory = builder.Configuration["Mnemo:DataDirectory"]
    ?? Path.Combine(builder.Environment.ContentRootPath, "data");
builder.Services.AddDataProtection()
    .SetApplicationName("Mnemo")
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(dataDirectory, "keys")));
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration, dataDirectory);

var notesDirectory = builder.Configuration["Mnemo:NotesDirectory"]
    ?? Path.Combine(builder.Environment.ContentRootPath, "notes");
builder.Services.AddSingleton(new NotesFolder(Path.GetFullPath(notesDirectory, builder.Environment.ContentRootPath)));
builder.Services.AddHostedService<ImportNotesOnStartup>();
builder.Services.AddSingleton(new UploadLimits());
builder.Services.AddSingleton<NotesUploader>();
builder.Services.AddSingleton<MarkdownRenderer>();
builder.Services.AddSingleton<ServiceRunner>();
builder.Services.AddScoped<Toasts>();

var app = builder.Build();

app.Services.ApplyDatabaseMigrations();
foreach (var skipped in app.Services.GetRequiredService<LlmProviderSetup>().SkippedProviders)
{
    app.Logger.LogWarning("LLM provider skipped: {Problem}", skipped);
}

if (app.Services.GetRequiredService<LlmProviderCatalog>().Current().Count == 0)
{
    app.Logger.LogWarning(
        "No LLM provider configured: AI features are off. Enter a key on the Configuración page, or set " +
        "Llm:Providers:0:BaseUrl, ApiKey, AnswerModel and ExamModel (environment variables Llm__Providers__0__...); " +
        "see README, \"LLM access\".");
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

// No HTTPS redirection: the container serves plain HTTP on the private network,
// and Tailscale Serve terminates HTTPS in front of it.
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAntiforgery();

app.MapStaticAssets();
app.MapHealthChecks("/health");
app.MapNoteFiles();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

// Lets integration tests start the app with WebApplicationFactory<Program>.
public partial class Program;
