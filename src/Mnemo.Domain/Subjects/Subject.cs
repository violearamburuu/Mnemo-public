using Mnemo.Domain.Notes;

namespace Mnemo.Domain.Subjects;

/// <summary>
/// A course, imported from one top-level folder of the notes export.
/// Subjects never mix: every note, chunk and exam belongs to exactly one subject.
/// </summary>
public class Subject
{
    private readonly List<Note> _notes = [];

    // Required by EF Core.
    private Subject()
    {
        Name = string.Empty;
        FolderName = string.Empty;
    }

    public Subject(string name, string folderName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(folderName);
        Name = name;
        FolderName = folderName;
    }

    public int Id { get; private set; }

    /// <summary>Display name, without the Notion id.</summary>
    public string Name { get; private set; }

    /// <summary>Folder name exactly as it is on disk, used to match the subject on re-import.</summary>
    public string FolderName { get; private set; }

    public IReadOnlyCollection<Note> Notes => _notes;
}
