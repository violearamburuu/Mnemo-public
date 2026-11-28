using Microsoft.AspNetCore.DataProtection;
using Mnemo.Application;
using Mnemo.Infrastructure;
using Mnemo.Web.Components;
using Mnemo.Web.Importing;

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

var app = builder.Build();

app.Services.ApplyDatabaseMigrations();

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
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

// Lets integration tests start the app with WebApplicationFactory<Program>.
public partial class Program;
