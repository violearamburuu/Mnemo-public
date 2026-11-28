using Mnemo.Domain.Subjects;

namespace Mnemo.Domain.Notes;

/// <summary>One Markdown file from the notes export.</summary>
public class Note
{
    private readonly List<Chunk> _chunks = [];

    // Required by EF Core.
    private Note()
    {
        Title = string.Empty;
        RelativePath = string.Empty;
        ContentHash = string.Empty;
    }

    public Note(int subjectId, string title, string relativePath, string contentHash, DateTimeOffset importedAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(relativePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(contentHash);
        SubjectId = subjectId;
        Title = title;
        RelativePath = relativePath;
        ContentHash = contentHash;
        ImportedAt = importedAt;
    }

    public int Id { get; private set; }
    public int SubjectId { get; private set; }
    public Subject? Subject { get; private set; }

    public string Title { get; private set; }

    /// <summary>Path relative to the notes folder, with forward slashes (e.g. "Machine Learning/06-sesgo.md").</summary>
    public string RelativePath { get; private set; }

    /// <summary>SHA-256 of the normalized file content; an unchanged hash means the file is skipped on re-import.</summary>
    public string ContentHash { get; private set; }

    public DateTimeOffset ImportedAt { get; private set; }

    public IReadOnlyCollection<Chunk> Chunks => _chunks;

    public void ReplaceContent(string title, string contentHash, IEnumerable<Chunk> chunks, DateTimeOffset importedAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(contentHash);
        Title = title;
        ContentHash = contentHash;
        ImportedAt = importedAt;
        _chunks.Clear();
        _chunks.AddRange(chunks);
    }
}
