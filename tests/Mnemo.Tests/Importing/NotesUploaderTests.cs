using System.IO.Compression;
using System.Text;
using Mnemo.Web.Importing;

namespace Mnemo.Tests.Importing;

public sealed class NotesUploaderTests : IDisposable
{
    private static readonly byte[] PngBytes = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00];
    private static readonly byte[] JpegBytes = [0xFF, 0xD8, 0xFF, 0xE0, 0x00];

    private readonly TempNotesFolder _notes = new();

    public void Dispose() => _notes.Dispose();

    private NotesUploader CreateUploader(UploadLimits? limits = null) =>
        new(new NotesFolder(_notes.Root), limits ?? new UploadLimits());

    private string PathOf(string relativePath) => Path.Combine(_notes.Root, relativePath);

    private static async Task<UploadResult> UploadAsync(NotesUploader uploader, string fileName, Stream content)
    {
        using var upload = uploader.BeginUpload("Redes");
        var result = await upload.SaveAsync(fileName, content);
        upload.Commit();
        return result;
    }

    private bool StagingIsEmpty() =>
        !Directory.Exists(PathOf(NotesUploader.StagingFolderName))
        || Directory.GetFileSystemEntries(PathOf(NotesUploader.StagingFolderName)).Length == 0;

    private static MemoryStream Text(string content) => new(Encoding.UTF8.GetBytes(content));

    private static MemoryStream Zip(params (string Name, byte[] Content)[] entries)
    {
        var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, content) in entries)
            {
                using var entryStream = archive.CreateEntry(name).Open();
                entryStream.Write(content);
            }
        }

        stream.Position = 0;
        return stream;
    }

    [Theory]
    [InlineData(".png", new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })]
    [InlineData(".jpg", new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 })]
    [InlineData(".JPEG", new byte[] { 0xFF, 0xD8, 0xFF, 0xDB })]
    [InlineData(".gif", new byte[] { 0x47, 0x49, 0x46, 0x38, 0x39, 0x61 })]
    [InlineData(".webp", new byte[] { 0x52, 0x49, 0x46, 0x46, 1, 2, 3, 4, 0x57, 0x45, 0x42, 0x50 })]
    [InlineData(".zip", new byte[] { 0x50, 0x4B, 0x03, 0x04 })]
    [InlineData(".md", new byte[] { 0x23, 0x20, 0xC3, 0xA1 })]
    public void Content_matching_its_extension_is_accepted(string extension, byte[] content) =>
        Assert.True(UploadFileTypes.ContentMatches(extension, content));

    [Theory]
    [InlineData(".png", new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 })]
    [InlineData(".jpg", new byte[] { 0x89, 0x50, 0x4E, 0x47 })]
    [InlineData(".webp", new byte[] { 0x52, 0x49, 0x46, 0x46, 1, 2, 3, 4, 0x57, 0x41, 0x56, 0x45 })]
    [InlineData(".zip", new byte[] { 0x4D, 0x5A, 0x90, 0x00 })]
    [InlineData(".md", new byte[] { 0x23, 0xC3, 0x28 })]
    [InlineData(".md", new byte[] { 0x23, 0x00, 0x41 })]
    [InlineData(".png", new byte[0])]
    [InlineData(".pdf", new byte[] { 0x25, 0x50, 0x44, 0x46 })]
    public void Content_not_matching_its_extension_is_refused(string extension, byte[] content) =>
        Assert.False(UploadFileTypes.ContentMatches(extension, content));

    [Theory]
    [InlineData("Redes")]
    [InlineData("Teoría de la Computación")]
    [InlineData("DA2 2026")]
    public void Valid_names_are_accepted(string name) => Assert.True(NotesUploader.IsValidName(name));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("..")]
    [InlineData(".oculta")]
    [InlineData("termina.")]
    [InlineData("a/b")]
    [InlineData("a\\b")]
    [InlineData("¿qué?")]
    [InlineData(" Redes")]
    public void Unsafe_names_are_refused(string name) => Assert.False(NotesUploader.IsValidName(name));

    [Fact]
    public void A_typed_subject_name_matches_an_existing_folder_by_its_display_name()
    {
        Directory.CreateDirectory(PathOf("Redes 1a2b3c4d5e6f7a8b9c0d1e2f3a4b5c6d"));

        var folder = CreateUploader().ResolveSubjectFolder("  redes ");

        Assert.Equal("Redes 1a2b3c4d5e6f7a8b9c0d1e2f3a4b5c6d", folder);
    }

    [Fact]
    public void A_new_subject_name_becomes_its_own_folder() =>
        Assert.Equal("Sistemas Operativos", CreateUploader().ResolveSubjectFolder("Sistemas Operativos"));

    [Fact]
    public void An_invalid_subject_name_is_refused()
    {
        var exception = Assert.Throws<UploadRejectedException>(() => CreateUploader().ResolveSubjectFolder("../data"));

        Assert.Equal(UploadRejection.InvalidSubjectName, exception.Reason);
    }

    [Fact]
    public async Task A_markdown_file_is_saved_in_the_subject_folder()
    {
        var result = await UploadAsync(CreateUploader(), "Capas.md", Text("# Capas"));

        Assert.Equal(1, result.SavedFiles);
        Assert.Equal("# Capas", File.ReadAllText(PathOf("Redes/Capas.md")));
    }

    [Fact]
    public async Task An_existing_file_is_replaced()
    {
        _notes.Write("Redes/Capas.md", "vieja");

        await UploadAsync(CreateUploader(), "Capas.md", Text("nueva"));

        Assert.Equal("nueva", File.ReadAllText(PathOf("Redes/Capas.md")));
    }

    [Fact]
    public async Task No_staged_file_is_left_behind()
    {
        await UploadAsync(CreateUploader(), "red.png", new MemoryStream(PngBytes));

        Assert.Equal(["red.png"], Directory.GetFiles(PathOf("Redes")).Select(Path.GetFileName));
        Assert.True(StagingIsEmpty());
    }

    [Fact]
    public async Task Nothing_reaches_the_subject_before_the_upload_is_committed()
    {
        using var upload = CreateUploader().BeginUpload("Redes");

        await upload.SaveAsync("Capas.md", Text("# Capas"));

        Assert.False(File.Exists(PathOf("Redes/Capas.md")));
        Assert.Equal(1, upload.Commit());
        Assert.True(File.Exists(PathOf("Redes/Capas.md")));
    }

    [Fact]
    public async Task A_cancelled_upload_leaves_the_notes_as_they_were()
    {
        _notes.Write("Redes/Capas.md", "vieja");
        var uploader = CreateUploader();

        using (var upload = uploader.BeginUpload("Redes"))
        {
            await upload.SaveAsync("Capas.md", Text("nueva"));
            await upload.SaveAsync("TCP.md", Text("# TCP"));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => upload.SaveAsync("UDP.md", Text("# UDP"), new CancellationToken(canceled: true)));
        }

        Assert.Equal("vieja", File.ReadAllText(PathOf("Redes/Capas.md")));
        Assert.False(File.Exists(PathOf("Redes/TCP.md")));
        Assert.True(StagingIsEmpty());
    }

    [Fact]
    public void Leftover_staging_folders_are_deleted()
    {
        _notes.Write($"{NotesUploader.StagingFolderName}/abc/Redes.md", "# Redes");

        CreateUploader().DeleteLeftoverUploads();

        Assert.False(Directory.Exists(PathOf(NotesUploader.StagingFolderName)));
    }

    [Theory]
    [InlineData("apunte.pdf", UploadRejection.UnsupportedFormat)]
    [InlineData("script.exe", UploadRejection.UnsupportedFormat)]
    [InlineData("sin-extension", UploadRejection.UnsupportedFormat)]
    [InlineData("../escape.md", UploadRejection.InvalidFileName)]
    public async Task Refused_file_names_write_nothing(string fileName, UploadRejection expected)
    {
        var exception = await Assert.ThrowsAsync<UploadRejectedException>(
            () => UploadAsync(CreateUploader(), fileName, Text("# hola")));

        Assert.Equal(expected, exception.Reason);
        Assert.False(Directory.Exists(PathOf("Redes")));
    }

    [Fact]
    public async Task A_file_whose_bytes_dont_match_its_extension_is_refused()
    {
        var exception = await Assert.ThrowsAsync<UploadRejectedException>(
            () => UploadAsync(CreateUploader(), "foto.png", new MemoryStream(JpegBytes)));

        Assert.Equal(UploadRejection.ContentMismatch, exception.Reason);
        Assert.False(File.Exists(PathOf("Redes/foto.png")));
    }

    [Fact]
    public async Task A_file_over_the_size_limit_is_refused()
    {
        var uploader = CreateUploader(new UploadLimits(MaxFileBytes: 10));

        var exception = await Assert.ThrowsAsync<UploadRejectedException>(
            () => UploadAsync(uploader, "largo.md", Text("más de diez bytes")));

        Assert.Equal(UploadRejection.TooLarge, exception.Reason);
        Assert.False(File.Exists(PathOf("Redes/largo.md")));
    }

    [Fact]
    public async Task A_zip_is_extracted_with_its_folders()
    {
        var zip = Zip(
            ("Redes 1a2b3c4d5e6f7a8b9c0d1e2f3a4b5c6d.md", "# Redes"u8.ToArray()),
            ("Redes 1a2b3c4d5e6f7a8b9c0d1e2f3a4b5c6d/Capas.md", "# Capas"u8.ToArray()),
            ("Redes 1a2b3c4d5e6f7a8b9c0d1e2f3a4b5c6d/image.png", PngBytes));

        var result = await UploadAsync(CreateUploader(), "Export.zip", zip);

        Assert.Equal(3, result.SavedFiles);
        Assert.Empty(result.SkippedFiles);
        var page = "Redes/Redes 1a2b3c4d5e6f7a8b9c0d1e2f3a4b5c6d";
        Assert.True(File.Exists(PathOf($"{page}/Redes 1a2b3c4d5e6f7a8b9c0d1e2f3a4b5c6d.md")));
        Assert.True(File.Exists(PathOf($"{page}/Redes 1a2b3c4d5e6f7a8b9c0d1e2f3a4b5c6d/Capas.md")));
        Assert.True(File.Exists(PathOf($"{page}/Redes 1a2b3c4d5e6f7a8b9c0d1e2f3a4b5c6d/image.png")));
    }

    [Fact]
    public async Task Page_exports_go_to_their_own_folder_so_their_images_dont_collide()
    {
        var uploader = CreateUploader();

        await UploadAsync(uploader, "A.zip", Zip(("Capas.md", "# Capas"u8.ToArray()), ("image.png", PngBytes)));
        await UploadAsync(uploader, "B.zip", Zip(("TCP.md", "# TCP"u8.ToArray()), ("image.png", PngBytes)));

        Assert.True(File.Exists(PathOf("Redes/Capas/image.png")));
        Assert.True(File.Exists(PathOf("Redes/TCP/image.png")));
    }

    [Fact]
    public async Task A_zip_with_several_notes_at_its_root_is_extracted_into_the_subject_folder()
    {
        var zip = Zip(("Capas.md", "# Capas"u8.ToArray()), ("TCP.md", "# TCP"u8.ToArray()));

        await UploadAsync(CreateUploader(), "Export.zip", zip);

        Assert.True(File.Exists(PathOf("Redes/Capas.md")));
        Assert.True(File.Exists(PathOf("Redes/TCP.md")));
    }

    [Fact]
    public async Task Zip_entries_that_mnemo_doesnt_use_or_that_lie_about_their_type_are_skipped()
    {
        var zip = Zip(
            ("Capas.md", "# Capas"u8.ToArray()),
            ("Tabla.csv", "a,b"u8.ToArray()),
            ("falsa.png", JpegBytes));

        var result = await UploadAsync(CreateUploader(), "Export.zip", zip);

        Assert.Equal(1, result.SavedFiles);
        Assert.Equal(["Tabla.csv", "falsa.png"], result.SkippedFiles);
        Assert.True(File.Exists(PathOf("Redes/Capas/Capas.md")));
        Assert.False(File.Exists(PathOf("Redes/Capas/falsa.png")));
    }

    [Theory]
    [InlineData("../fuera.md")]
    [InlineData("Capas/../../fuera.md")]
    [InlineData("/fuera.md")]
    public async Task A_zip_with_a_path_outside_the_subject_writes_nothing(string evilPath)
    {
        var zip = Zip(("Capas.md", "# Capas"u8.ToArray()), (evilPath, "# mal"u8.ToArray()));

        var exception = await Assert.ThrowsAsync<UploadRejectedException>(
            () => UploadAsync(CreateUploader(), "Export.zip", zip));

        Assert.Equal(UploadRejection.UnsafeZipPath, exception.Reason);
        Assert.False(Directory.Exists(PathOf("Redes")));
        Assert.False(File.Exists(PathOf("fuera.md")));
        Assert.False(File.Exists(PathOf("Redes/fuera.md")));
    }

    [Fact]
    public async Task A_zip_that_expands_past_the_limit_is_refused()
    {
        var uploader = CreateUploader(new UploadLimits(MaxExtractedBytes: 100));
        var zip = Zip(("grande.md", Encoding.UTF8.GetBytes(new string('a', 1000))));

        var exception = await Assert.ThrowsAsync<UploadRejectedException>(
            () => UploadAsync(uploader, "Export.zip", zip));

        Assert.Equal(UploadRejection.TooLarge, exception.Reason);
        Assert.False(File.Exists(PathOf("Redes/grande.md")));
    }

    [Fact]
    public async Task A_zip_with_too_many_entries_is_refused()
    {
        var uploader = CreateUploader(new UploadLimits(MaxZipEntries: 2));
        var zip = Zip(("a.md", "a"u8.ToArray()), ("b.md", "b"u8.ToArray()), ("c.md", "c"u8.ToArray()));

        var exception = await Assert.ThrowsAsync<UploadRejectedException>(
            () => UploadAsync(uploader, "Export.zip", zip));

        Assert.Equal(UploadRejection.TooLarge, exception.Reason);
    }

    [Fact]
    public async Task A_file_named_zip_that_isnt_one_is_refused()
    {
        var exception = await Assert.ThrowsAsync<UploadRejectedException>(
            () => UploadAsync(CreateUploader(), "Export.zip", Text("no soy un zip")));

        Assert.Equal(UploadRejection.ContentMismatch, exception.Reason);
    }

    [Fact]
    public async Task A_damaged_zip_is_refused()
    {
        var bytes = Zip(("Capas.md", "# Capas"u8.ToArray())).ToArray()[..10];

        var exception = await Assert.ThrowsAsync<UploadRejectedException>(
            () => UploadAsync(CreateUploader(), "Export.zip", new MemoryStream(bytes)));

        Assert.Equal(UploadRejection.InvalidZip, exception.Reason);
    }

    [Fact]
    public async Task Notion_part_zips_inside_the_export_are_extracted_one_level_deep()
    {
        var part = Zip(("Redes/Capas.md", "# Capas"u8.ToArray())).ToArray();
        var innermost = Zip(("Otro.md", "# Otro"u8.ToArray())).ToArray();
        var partWithZip = Zip(("Dentro.zip", innermost)).ToArray();
        var zip = Zip(("Export-Part-1.zip", part), ("Export-Part-2.zip", partWithZip));

        var result = await UploadAsync(CreateUploader(), "Export.zip", zip);

        Assert.Equal(1, result.SavedFiles);
        Assert.Equal(["Dentro.zip"], result.SkippedFiles);
        Assert.True(File.Exists(PathOf("Redes/Redes/Capas.md")));
    }
}
