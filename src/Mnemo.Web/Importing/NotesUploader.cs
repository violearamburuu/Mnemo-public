using System.IO.Compression;
using Mnemo.Domain.Notes;

namespace Mnemo.Web.Importing;

public sealed record UploadResult(int SavedFiles, IReadOnlyList<string> SkippedFiles);

public sealed class NotesUploader(NotesFolder notesFolder, UploadLimits limits)
{
    public const string StagingFolderName = ".uploads";
    private const int MaxNameLength = 150;
    private static readonly char[] ForbiddenNameChars = ['/', '\\', ':', '*', '?', '"', '<', '>', '|'];

    public IReadOnlyList<string> GetSubjectFolders()
    {
        if (!Directory.Exists(notesFolder.Path))
        {
            return [];
        }

        return Directory.GetDirectories(notesFolder.Path)
            .Select(path => Path.GetFileName(path))
            .Where(IsValidName)
            .Order(StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    public string ResolveSubjectFolder(string subjectName)
    {
        var name = subjectName.Trim();
        if (!IsValidName(name))
        {
            throw new UploadRejectedException(UploadRejection.InvalidSubjectName, subjectName);
        }

        return GetSubjectFolders().FirstOrDefault(folder =>
                   string.Equals(folder, name, StringComparison.OrdinalIgnoreCase)
                   || string.Equals(NotionName.Clean(folder), name, StringComparison.OrdinalIgnoreCase))
               ?? name;
    }

    public NotesUpload BeginUpload(string subjectFolder)
    {
        if (!IsValidName(subjectFolder))
        {
            throw new UploadRejectedException(UploadRejection.InvalidSubjectName, subjectFolder);
        }

        var notesRoot = Path.GetFullPath(notesFolder.Path);
        var stagingDirectory = Path.Combine(notesRoot, StagingFolderName, Guid.NewGuid().ToString("N"));
        return new NotesUpload(this, stagingDirectory, Path.Combine(notesRoot, subjectFolder));
    }

    public void DeleteLeftoverUploads()
    {
        var stagingRoot = Path.Combine(notesFolder.Path, StagingFolderName);
        if (Directory.Exists(stagingRoot))
        {
            Directory.Delete(stagingRoot, recursive: true);
        }
    }

    internal async Task<UploadResult> SaveIntoAsync(
        string directory, string fileName, Stream content, CancellationToken cancellationToken)
    {
        if (!IsValidName(fileName))
        {
            throw new UploadRejectedException(UploadRejection.InvalidFileName, fileName);
        }

        var extension = UploadFileTypes.ExtensionOf(fileName);
        if (!UploadFileTypes.IsAllowed(extension))
        {
            throw new UploadRejectedException(UploadRejection.UnsupportedFormat, fileName);
        }

        if (extension == UploadFileTypes.Zip)
        {
            return await SaveZipAsync(directory, fileName, content, cancellationToken);
        }

        await SaveFileAsync(Path.Combine(directory, fileName), fileName, content, cancellationToken);
        return new UploadResult(1, []);
    }

    public static bool IsValidName(string name) =>
        !string.IsNullOrWhiteSpace(name)
        && name.Length <= MaxNameLength
        && name == name.Trim()
        && !name.StartsWith('.')
        && !name.EndsWith('.')
        && name.IndexOfAny(ForbiddenNameChars) < 0
        && !name.Any(char.IsControl);

    private async Task<long> SaveFileAsync(string targetPath, string displayName, Stream content, CancellationToken cancellationToken)
    {
        var bytes = await ReadLimitedAsync(content, limits.MaxFileBytes, displayName, cancellationToken);
        if (!UploadFileTypes.ContentMatches(Path.GetExtension(targetPath), bytes))
        {
            throw new UploadRejectedException(UploadRejection.ContentMismatch, displayName);
        }

        Directory.CreateDirectory(Path.GetDirectoryName(targetPath)!);
        try
        {
            await File.WriteAllBytesAsync(targetPath, bytes, cancellationToken);
        }
        catch
        {
            File.Delete(targetPath);
            throw;
        }

        return bytes.Length;
    }

    private async Task<UploadResult> SaveZipAsync(
        string subjectDirectory, string zipName, Stream content, CancellationToken cancellationToken)
    {
        var tempZip = Path.Combine(Path.GetTempPath(), $"mnemo-upload-{Guid.NewGuid():N}.zip");
        try
        {
            await CopyToFileAsync(content, tempZip, zipName, cancellationToken);
            var extraction = new Extraction();
            await ExtractZipAsync(tempZip, zipName, subjectDirectory, extraction, allowNestedZips: true, cancellationToken);
            return new UploadResult(extraction.SavedFiles, extraction.SkippedFiles);
        }
        finally
        {
            File.Delete(tempZip);
        }
    }

    private async Task ExtractZipAsync(
        string zipPath, string zipName, string subjectDirectory, Extraction extraction, bool allowNestedZips,
        CancellationToken cancellationToken)
    {
        if (!await HasZipHeaderAsync(zipPath, cancellationToken))
        {
            throw new UploadRejectedException(UploadRejection.ContentMismatch, zipName);
        }

        using var archive = OpenZip(zipPath, zipName);
        var files = archive.Entries.Where(entry => entry.Name.Length > 0).ToList();

        extraction.Entries += files.Count;
        if (extraction.Entries > limits.MaxZipEntries || files.Sum(entry => entry.Length) > limits.MaxExtractedBytes)
        {
            throw new UploadRejectedException(UploadRejection.TooLarge, zipName);
        }

        var targetDirectory = TargetDirectoryFor(files, subjectDirectory);

        // Every path is checked before anything is written, so a malicious zip leaves the folder untouched.
        var targets = files
            .Select(entry => (Entry: entry, Path: ResolveEntryPath(targetDirectory, entry.FullName)
                ?? throw new UploadRejectedException(UploadRejection.UnsafeZipPath, zipName)))
            .ToList();

        foreach (var (entry, targetPath) in targets)
        {
            var extension = UploadFileTypes.ExtensionOf(entry.Name);
            if (extension == UploadFileTypes.Zip && allowNestedZips)
            {
                // Large Notion exports come as a zip of "Part-N.zip" files.
                await ExtractNestedZipAsync(entry, subjectDirectory, extraction, cancellationToken);
                continue;
            }

            if (!UploadFileTypes.IsAllowed(extension) || extension == UploadFileTypes.Zip)
            {
                extraction.SkippedFiles.Add(entry.FullName);
                continue;
            }

            try
            {
                await using var entryStream = OpenEntry(entry, zipName);
                extraction.ExtractedBytes += await SaveFileAsync(targetPath, entry.FullName, entryStream, cancellationToken);
                extraction.SavedFiles++;
            }
            catch (UploadRejectedException exception)
                when (exception.Reason is UploadRejection.ContentMismatch or UploadRejection.TooLarge)
            {
                extraction.SkippedFiles.Add(entry.FullName);
            }

            // The sizes in a zip's directory can lie, so the real bytes count too.
            if (extraction.ExtractedBytes > limits.MaxExtractedBytes)
            {
                throw new UploadRejectedException(UploadRejection.TooLarge, zipName);
            }
        }
    }

    private async Task ExtractNestedZipAsync(
        ZipArchiveEntry entry, string subjectDirectory, Extraction extraction, CancellationToken cancellationToken)
    {
        var tempZip = Path.Combine(Path.GetTempPath(), $"mnemo-upload-{Guid.NewGuid():N}.zip");
        try
        {
            await using (var entryStream = OpenEntry(entry, entry.FullName))
            {
                await CopyToFileAsync(entryStream, tempZip, entry.FullName, cancellationToken);
            }

            await ExtractZipAsync(tempZip, entry.FullName, subjectDirectory, extraction, allowNestedZips: false, cancellationToken);
        }
        finally
        {
            File.Delete(tempZip);
        }
    }

    // A Notion page export has its .md and "image.png" files at the zip root. Extracting it into a folder named
    // after the page keeps two pages' images from overwriting each other, and the name stays the same on re-export.
    private static string TargetDirectoryFor(IReadOnlyList<ZipArchiveEntry> files, string subjectDirectory)
    {
        var rootNotes = files
            .Where(entry => !entry.FullName.Replace('\\', '/').Contains('/'))
            .Where(entry => UploadFileTypes.ExtensionOf(entry.Name) == UploadFileTypes.Markdown)
            .ToList();

        if (rootNotes.Count != 1)
        {
            return subjectDirectory;
        }

        var pageName = Path.GetFileNameWithoutExtension(rootNotes[0].Name);
        return IsValidName(pageName) ? Path.Combine(subjectDirectory, pageName) : subjectDirectory;
    }

    private static string? ResolveEntryPath(string subjectDirectory, string entryName)
    {
        var relativePath = entryName.Replace('\\', '/');
        if (relativePath.StartsWith('/') || Path.IsPathRooted(relativePath))
        {
            return null;
        }

        var root = subjectDirectory.EndsWith(Path.DirectorySeparatorChar) ? subjectDirectory : subjectDirectory + Path.DirectorySeparatorChar;
        var fullPath = Path.GetFullPath(Path.Combine(subjectDirectory, relativePath));
        return fullPath.StartsWith(root, StringComparison.Ordinal) ? fullPath : null;
    }

    private static ZipArchive OpenZip(string zipPath, string zipName)
    {
        try
        {
            return ZipFile.OpenRead(zipPath);
        }
        catch (InvalidDataException)
        {
            throw new UploadRejectedException(UploadRejection.InvalidZip, zipName);
        }
    }

    private static Stream OpenEntry(ZipArchiveEntry entry, string zipName)
    {
        try
        {
            return entry.Open();
        }
        catch (InvalidDataException)
        {
            throw new UploadRejectedException(UploadRejection.InvalidZip, zipName);
        }
    }

    private static async Task<bool> HasZipHeaderAsync(string zipPath, CancellationToken cancellationToken)
    {
        var header = new byte[4];
        await using var file = File.OpenRead(zipPath);
        var read = await file.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, cancellationToken);
        return UploadFileTypes.ContentMatches(UploadFileTypes.Zip, header.AsSpan(0, read));
    }

    private async Task CopyToFileAsync(Stream source, string targetPath, string displayName, CancellationToken cancellationToken)
    {
        await using var target = File.Create(targetPath);
        await CopyLimitedAsync(source, target, limits.MaxZipBytes, displayName, cancellationToken);
    }

    private static async Task<byte[]> ReadLimitedAsync(Stream source, long maxBytes, string displayName, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        await CopyLimitedAsync(source, buffer, maxBytes, displayName, cancellationToken);
        return buffer.ToArray();
    }

    private static async Task CopyLimitedAsync(
        Stream source, Stream target, long maxBytes, string displayName, CancellationToken cancellationToken)
    {
        var buffer = new byte[81920];
        long total = 0;
        int read;
        try
        {
            while ((read = await source.ReadAsync(buffer, cancellationToken)) > 0)
            {
                total += read;
                if (total > maxBytes)
                {
                    throw new UploadRejectedException(UploadRejection.TooLarge, displayName);
                }

                await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
            }
        }
        catch (InvalidDataException)
        {
            throw new UploadRejectedException(UploadRejection.InvalidZip, displayName);
        }
    }

    private sealed class Extraction
    {
        public int Entries { get; set; }
        public long ExtractedBytes { get; set; }
        public int SavedFiles { get; set; }
        public List<string> SkippedFiles { get; } = [];
    }
}
