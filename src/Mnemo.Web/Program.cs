using System.Globalization;
using Microsoft.AspNetCore.DataProtection;
using Mnemo.Application;
using Mnemo.Infrastructure;
using Mnemo.Infrastructure.Llm;
using Mnemo.Web.Components;
using Mnemo.Web.Desktop;
using Mnemo.Web.Importing;
using Mnemo.Web.Rendering;
using Mnemo.Web.Services;

// Spanish (Uruguay) for sorting, dates and numbers, whatever the server's locale is.
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = new CultureInfo("es-UY");

// The desktop build ships appsettings.Desktop.json next to the exe. Its folder is the content root, so the app
// finds wwwroot even when it is started from a shortcut with another working directory.
var desktopSettings = Path.Combine(AppContext.BaseDirectory, DesktopMode.SettingsFileName);
var builder = WebApplication.CreateBuilder(File.Exists(desktopSettings)
    ? new WebApplicationOptions { Args = args, ContentRootPath = AppContext.BaseDirectory }
    : new WebApplicationOptions { Args = args });
builder.Configuration.AddJsonFile(desktopSettings, optional: true);
var desktop = DesktopMode.IsOn(builder.Configuration);

using var singleInstance = desktop ? DesktopMode.TryClaimSingleInstance() : null;
if (desktop && singleInstance is null)
{
    DesktopMode.OpenBrowser();
    return;
}

if (desktop)
{
    Console.OutputEncoding = System.Text.Encoding.UTF8;
    // Loopback only: Mnemo has no login, so on a network anyone could read the notes and change the AI keys.
    builder.WebHost.UseUrls(DesktopMode.Url);
    // And only loopback host names: otherwise a website could rebind its own name to 127.0.0.1 (DNS rebinding)
    // and read Mnemo from the browser.
    builder.Configuration["AllowedHosts"] = DesktopMode.AllowedHosts;
}

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddHealthChecks();

// Persist data protection keys (antiforgery, circuit state) in the data volume,
// so open pages keep working after the container restarts.
var dataDirectory = builder.Configuration["Mnemo:DataDirectory"]
    ?? (desktop ? DesktopMode.DefaultFolder("data") : Path.Combine(builder.Environment.ContentRootPath, "data"));
builder.Services.AddDataProtection()
    .SetApplicationName("Mnemo")
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(dataDirectory, "keys")));
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration, dataDirectory);

var notesDirectory = builder.Configuration["Mnemo:NotesDirectory"]
    ?? (desktop ? DesktopMode.DefaultFolder("notes") : Path.Combine(builder.Environment.ContentRootPath, "notes"));
var notesPath = Path.GetFullPath(notesDirectory, builder.Environment.ContentRootPath);
if (desktop)
{
    Directory.CreateDirectory(notesPath);
}

builder.Services.AddSingleton(new NotesFolder(notesPath));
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

if (desktop)
{
    app.Lifetime.ApplicationStarted.Register(() =>
    {
        Console.WriteLine($"Mnemo está abierto en {DesktopMode.Url}");
        Console.WriteLine("No cierres esta ventana: si la cerrás, Mnemo se apaga.");
        DesktopMode.OpenBrowser();
    });
}

app.Run();

// Lets integration tests start the app with WebApplicationFactory<Program>.
public partial class Program;
