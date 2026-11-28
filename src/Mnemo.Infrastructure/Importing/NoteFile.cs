using System.Security.Cryptography;
using System.Text;
using Mnemo.Domain.Notes;

namespace Mnemo.Infrastructure.Importing;

/// <summary>A Markdown file found in the notes folder, with the subject it belongs to.</summary>
internal sealed record NoteFile(string RelativePath, string SubjectFolder, string FallbackTitle, string Content)
{
    /// <summary>Loose files at the root of the notes folder go to this subject.</summary>
    public const string LooseFilesSubject = "General";

    public static NoteFile Read(string notesDirectory, string fullPath)
    {
        var relativePath = Path.GetRelativePath(notesDirectory, fullPath).Replace('\\', '/');
        var firstSeparator = relativePath.IndexOf('/');
        var subjectFolder = firstSeparator > 0 ? relativePath[..firstSeparator] : LooseFilesSubject;
        var content = File.ReadAllText(fullPath).Replace("\r\n", "\n");
        return new NoteFile(relativePath, subjectFolder, NotionName.CleanFileName(fullPath), content);
    }

    /// <summary>Hash of the content with normalized line endings, so a CRLF/LF switch isn't a change.</summary>
    public string ComputeHash() => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Content)));
}
