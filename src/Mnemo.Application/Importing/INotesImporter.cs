namespace Mnemo.Application.Importing;

public interface INotesImporter
{
    /// <summary>
    /// Brings the database in line with the notes folder: new files are added, changed files
    /// replace their chunks, unchanged files are skipped and deleted files are removed.
    /// </summary>
    /// <exception cref="DirectoryNotFoundException">
    /// The folder doesn't exist. Nothing is deleted in that case, so a missing mount can't wipe the notes.
    /// </exception>
    Task<ImportReport> ImportAsync(string notesDirectory, CancellationToken cancellationToken = default);
}
