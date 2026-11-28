namespace Mnemo.Tests.Importing;

/// <summary>A throwaway notes folder that looks like a Notion export. Deleted on dispose.</summary>
public sealed class TempNotesFolder : IDisposable
{
    public TempNotesFolder()
    {
        Root = Path.Combine(Path.GetTempPath(), "mnemo-tests", Guid.NewGuid().ToString("N"), "notes");
        Directory.CreateDirectory(Root);
    }

    public string Root { get; }

    public void Write(string relativePath, string content)
    {
        var path = Path.Combine(Root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }

    public void Delete(string relativePath) => File.Delete(Path.Combine(Root, relativePath));

    public void Dispose()
    {
        try
        {
            Directory.Delete(Path.GetDirectoryName(Root)!, recursive: true);
        }
        catch (IOException)
        {
            // A leftover temp folder is harmless.
        }
    }
}
