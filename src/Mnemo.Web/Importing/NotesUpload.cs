namespace Mnemo.Web.Importing;

// Files are staged in a hidden folder and only moved into the subject when the whole upload finished,
// so a cancelled upload leaves the notes exactly as they were, including files it would have replaced.
public sealed class NotesUpload : IDisposable
{
    private readonly NotesUploader _uploader;
    private readonly string _stagingDirectory;
    private readonly string _subjectDirectory;
    private bool _committed;

    internal NotesUpload(NotesUploader uploader, string stagingDirectory, string subjectDirectory)
    {
        _uploader = uploader;
        _stagingDirectory = stagingDirectory;
        _subjectDirectory = subjectDirectory;
    }

    public Task<UploadResult> SaveAsync(string fileName, Stream content, CancellationToken cancellationToken = default)
    {
        if (_committed)
        {
            throw new InvalidOperationException("The upload was already committed.");
        }

        return _uploader.SaveIntoAsync(_stagingDirectory, fileName, content, cancellationToken);
    }

    public int Commit()
    {
        if (_committed)
        {
            throw new InvalidOperationException("The upload was already committed.");
        }

        _committed = true;
        if (!Directory.Exists(_stagingDirectory))
        {
            return 0;
        }

        var stagedFiles = Directory.GetFiles(_stagingDirectory, "*", SearchOption.AllDirectories);
        foreach (var stagedFile in stagedFiles)
        {
            var targetPath = Path.Combine(_subjectDirectory, Path.GetRelativePath(_stagingDirectory, stagedFile));
            Directory.CreateDirectory(Path.GetDirectoryName(targetPath)!);
            File.Move(stagedFile, targetPath, overwrite: true);
        }

        DeleteStagingDirectory();
        return stagedFiles.Length;
    }

    public void Dispose() => DeleteStagingDirectory();

    private void DeleteStagingDirectory()
    {
        try
        {
            Directory.Delete(_stagingDirectory, recursive: true);
        }
        catch (DirectoryNotFoundException)
        {
        }
    }
}
