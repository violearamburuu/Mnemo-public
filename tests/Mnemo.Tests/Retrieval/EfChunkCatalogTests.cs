using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Mnemo.Application.Importing;
using Mnemo.Infrastructure.Importing;
using Mnemo.Infrastructure.Search;
using Mnemo.Tests.Importing;
using Mnemo.Tests.Persistence;

namespace Mnemo.Tests.Retrieval;

public sealed class EfChunkCatalogTests : IAsyncLifetime
{
    private readonly TestDatabase _database = new();
    private readonly TempNotesFolder _notes = new();

    public async Task InitializeAsync()
    {
        _notes.Write("ML/Sesgo.md", "# Sesgo\n## Uno\nA.\n## Dos\nB.");
        _notes.Write("ML/Ensembles.md", "# Ensembles\n## Bagging\nC.");
        _notes.Write("Redes/Ruteo.md", "# Ruteo\n## OSPF\nD.");
        var importer = new NotesImporter(_database.CreateContext(), new MarkdownChunker(),
            new FakeTimeProvider(), NullLogger<NotesImporter>.Instance);
        await importer.ImportAsync(_notes.Root);
    }

    public Task DisposeAsync()
    {
        _database.Dispose();
        _notes.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task GetChunks_ReturnsOnlyTheSubjectsChunksInReadingOrder()
    {
        var chunks = await new EfChunkCatalog(_database.CreateContext()).GetChunksAsync(SubjectId("ML"));

        Assert.Equal(["Ensembles › Bagging", "Sesgo › Uno", "Sesgo › Dos"],
            chunks.Select(c => $"{c.NoteTitle} › {c.HeadingPath}"));
    }

    [Fact]
    public async Task GetChunks_ForANote_ReturnsOnlyThatNote()
    {
        var noteId = NoteId("ML/Sesgo.md");

        var chunks = await new EfChunkCatalog(_database.CreateContext()).GetChunksAsync(SubjectId("ML"), noteId);

        Assert.All(chunks, c => Assert.Equal(noteId, c.NoteId));
        Assert.Equal(2, chunks.Count);
    }

    [Fact]
    public async Task GetChunks_NoteFromAnotherSubject_ReturnsNothing()
    {
        var chunks = await new EfChunkCatalog(_database.CreateContext())
            .GetChunksAsync(SubjectId("ML"), NoteId("Redes/Ruteo.md"));

        Assert.Empty(chunks);
    }

    private int SubjectId(string folder)
    {
        using var context = _database.CreateContext();
        return context.Subjects.Single(s => s.FolderName == folder).Id;
    }

    private int NoteId(string path)
    {
        using var context = _database.CreateContext();
        return context.Notes.Single(n => n.RelativePath == path).Id;
    }
}
