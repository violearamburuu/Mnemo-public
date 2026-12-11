using Mnemo.Application.Importing;

namespace Mnemo.Web.Importing;

/// <summary>
/// Imports the notes folder once when the app starts, in the background,
/// so /health and the UI are available while it runs.
/// </summary>
public sealed class ImportNotesOnStartup(
    IServiceScopeFactory scopeFactory,
    NotesFolder notesFolder,
    NotesUploader uploader,
    ILogger<ImportNotesOnStartup> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!Directory.Exists(notesFolder.Path))
        {
            logger.LogWarning("Notes folder {NotesFolder} doesn't exist, skipping the startup import", notesFolder.Path);
            return;
        }

        try
        {
            uploader.DeleteLeftoverUploads();
            await using var scope = scopeFactory.CreateAsyncScope();
            var importer = scope.ServiceProvider.GetRequiredService<INotesImporter>();
            await importer.ImportAsync(notesFolder.Path, stoppingToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // The app stays usable with the notes from the last successful import.
            logger.LogError(exception, "Startup import of {NotesFolder} failed", notesFolder.Path);
        }
    }
}
