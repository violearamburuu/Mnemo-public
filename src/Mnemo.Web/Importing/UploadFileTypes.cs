using System.Text.Unicode;

namespace Mnemo.Web.Importing;

public static class UploadFileTypes
{
    public const string Markdown = ".md";
    public const string Zip = ".zip";

    public static IReadOnlyList<string> Extensions { get; } = [Markdown, ".png", ".jpg", ".jpeg", ".gif", ".webp", Zip];

    public static string Accept { get; } = string.Join(',', Extensions);

    private static ReadOnlySpan<byte> PngHeader => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static ReadOnlySpan<byte> JpegHeader => [0xFF, 0xD8, 0xFF];
    private static ReadOnlySpan<byte> ZipHeader => [0x50, 0x4B, 0x03, 0x04];

    public static string ExtensionOf(string fileName) => Path.GetExtension(fileName).ToLowerInvariant();

    public static bool IsAllowed(string extension) => Extensions.Contains(extension.ToLowerInvariant());

    public static bool ContentMatches(string extension, ReadOnlySpan<byte> content) =>
        extension.ToLowerInvariant() switch
        {
            Markdown => !content.Contains((byte)0) && Utf8.IsValid(content),
            ".png" => content.StartsWith(PngHeader),
            ".jpg" or ".jpeg" => content.StartsWith(JpegHeader),
            ".gif" => content.StartsWith("GIF87a"u8) || content.StartsWith("GIF89a"u8),
            ".webp" => content.Length >= 12 && content.StartsWith("RIFF"u8) && content[8..12].SequenceEqual("WEBP"u8),
            Zip => content.StartsWith(ZipHeader),
            _ => false,
        };
}
