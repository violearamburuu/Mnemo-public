using Microsoft.AspNetCore.StaticFiles;
using Mnemo.Application.Browsing;

namespace Mnemo.Web.Importing;

/// <summary>
/// Serves the images of a note from its folder in the notes export, so diagrams show on the note page.
/// Only image files, and only from inside the notes folder: a path like "../../data/mnemo.db" is refused.
/// </summary>
public static class NoteFilesEndpoint
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".gif", ".webp",
    };

    private static readonly FileExtensionContentTypeProvider ContentTypes = new();

    public static string BaseUrl(int noteId) => $"apuntes/archivo/{noteId}/";

    public static IEndpointRouteBuilder MapNoteFiles(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/apuntes/archivo/{noteId:int}/{**path}", ServeAsync);
        return endpoints;
    }

    private static async Task<IResult> ServeAsync(
        int noteId, string? path, INotesCatalog catalog, NotesFolder notesFolder, CancellationToken cancellationToken)
    {
        var notePath = await catalog.GetNotePathAsync(noteId, cancellationToken);
        if (notePath is null || string.IsNullOrWhiteSpace(path))
        {
            return Results.NotFound();
        }

        var fullPath = Resolve(notesFolder.Path, notePath, path);
        if (fullPath is null || !File.Exists(fullPath) || !ContentTypes.TryGetContentType(fullPath, out var contentType))
        {
            return Results.NotFound();
        }

        return Results.File(fullPath, contentType, lastModified: File.GetLastWriteTimeUtc(fullPath));
    }

    /// <returns>The file's full path, or null if it is not an image inside the notes folder.</returns>
    public static string? Resolve(string notesRoot, string notePath, string requestedPath)
    {
        if (!AllowedExtensions.Contains(Path.GetExtension(requestedPath)))
        {
            return null;
        }

        var root = Path.GetFullPath(notesRoot);
        var noteDirectory = Path.GetDirectoryName(Path.Combine(root, notePath)) ?? root;
        var fullPath = Path.GetFullPath(Path.Combine(noteDirectory, requestedPath));
        var rootWithSeparator = root.EndsWith(Path.DirectorySeparatorChar) ? root : root + Path.DirectorySeparatorChar;
        return fullPath.StartsWith(rootWithSeparator, StringComparison.Ordinal) ? fullPath : null;
    }
}
