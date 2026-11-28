namespace Mnemo.Tests;

/// <summary>Access to the real Notion export samples copied next to the test assembly.</summary>
public static class SampleNotes
{
    public static string Folder => Path.Combine(AppContext.BaseDirectory, "sample-notes");

    public static IEnumerable<string> Files() =>
        Directory.EnumerateFiles(Folder, "*.md").OrderBy(path => path, StringComparer.Ordinal);

    public static TheoryData<string> FileNames()
    {
        var data = new TheoryData<string>();
        foreach (var file in Files())
        {
            data.Add(Path.GetFileName(file));
        }

        return data;
    }

    public static string Read(string fileName) => File.ReadAllText(Path.Combine(Folder, fileName));
}
