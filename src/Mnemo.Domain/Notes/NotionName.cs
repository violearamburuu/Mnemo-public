using System.Text.RegularExpressions;

namespace Mnemo.Domain.Notes;

/// <summary>
/// Notion exports append a 32-character hex id to file and folder names
/// ("Mi resumen 1a2b3c4d5e6f7a8b9c0d1e2f3a4b5c6d.md"). These helpers remove it for display.
/// </summary>
public static partial class NotionName
{
    [GeneratedRegex(@"\s+[0-9a-f]{32}$", RegexOptions.IgnoreCase)]
    private static partial Regex TrailingNotionId();

    /// <summary>Cleans a folder name or a name without extension.</summary>
    public static string Clean(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        var trimmed = name.Trim();
        var cleaned = TrailingNotionId().Replace(trimmed, string.Empty).Trim();
        // A name made of only the id is kept as is, rather than becoming empty.
        return cleaned.Length > 0 ? cleaned : trimmed;
    }

    /// <summary>Cleans a file name: drops the extension, then the Notion id.</summary>
    public static string CleanFileName(string fileName)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        return Clean(Path.GetFileNameWithoutExtension(fileName));
    }
}
