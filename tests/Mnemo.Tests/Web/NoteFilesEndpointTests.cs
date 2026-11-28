using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Mnemo.Application.Browsing;
using Mnemo.Web.Importing;
using Mnemo.Web.Rendering;

namespace Mnemo.Tests.Web;

public sealed class NoteFilesEndpointTests : IAsyncLifetime
{
    private static readonly byte[] PngBytes = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private readonly MnemoWebApplicationFactory _factory = new();
    private HttpClient _client = null!;
    private int _noteId;

    public async Task InitializeAsync()
    {
        // The endpoint reads from the app's own notes folder, so the notes go there.
        var notes = Path.Combine(_factory.DataDirectory, "notes");
        var noteFolder = Path.Combine(notes, "DA2", "Patrones");
        Directory.CreateDirectory(noteFolder);
        File.WriteAllText(Path.Combine(noteFolder, "Patrones.md"), "# Patrones\n## Singleton\n![image.png](image%201.png)");
        File.WriteAllBytes(Path.Combine(noteFolder, "image 1.png"), PngBytes);
        File.WriteAllText(Path.Combine(noteFolder, "secreto.txt"), "no");

        _client = _factory.CreateClient();
        await _factory.ImportNotesAsync(notes);
        await using var scope = _factory.Services.CreateAsyncScope();
        var catalog = scope.ServiceProvider.GetRequiredService<INotesCatalog>();
        var subject = (await catalog.GetSubjectsAsync()).Single();
        _noteId = (await catalog.GetSubjectAsync(subject.Id))!.Notes.Single().Id;
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
    }

    [Fact]
    public async Task ServesAnImageFromTheNotesFolder()
    {
        var response = await _client.GetAsync($"/apuntes/archivo/{_noteId}/image%201.png");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("image/png", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(PngBytes, await response.Content.ReadAsByteArrayAsync());
    }

    [Theory]
    [InlineData("secreto.txt")]               // not an image
    [InlineData("no-existe.png")]
    [InlineData("..%2F..%2F..%2Fmnemo.db")]   // outside the notes folder
    public async Task RefusesAnythingElse(string path)
    {
        var response = await _client.GetAsync($"/apuntes/archivo/{_noteId}/{path}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task RefusesUnknownNotes()
    {
        var response = await _client.GetAsync("/apuntes/archivo/9999/image%201.png");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task NotePage_PointsImagesAtTheEndpoint()
    {
        var html = await _client.GetStringAsync($"/apuntes/nota/{_noteId}");

        Assert.Contains($"src=\"apuntes/archivo/{_noteId}/image%201.png\"", html);
        Assert.Contains("loading=\"lazy\"", html);
    }

    [Theory]
    [InlineData("../../../data/mnemo.db.png")]
    [InlineData("../../../etc/passwd.png")]
    [InlineData("/etc/x.png")]
    public void Resolve_RefusesPathsOutsideTheNotesFolder(string requested)
    {
        var root = Path.Combine(Path.GetTempPath(), "notes-root");

        Assert.Null(NoteFilesEndpoint.Resolve(root, "DA2/Patrones/Patrones.md", requested));
    }

    [Fact]
    public void Resolve_FindsImagesNextToTheNote()
    {
        var root = Path.Combine(Path.GetTempPath(), "notes-root");

        Assert.Equal(Path.Combine(root, "DA2", "Patrones", "image 1.png"),
            NoteFilesEndpoint.Resolve(root, "DA2/Patrones/Patrones.md", "image 1.png"));
    }

    [Fact]
    public void Renderer_LeavesAbsoluteImageLinksAlone()
    {
        var html = new MarkdownRenderer().Render("![x](https://example.com/a.png)", "apuntes/archivo/1/").Value;

        Assert.Contains("src=\"https://example.com/a.png\"", html);
    }
}
