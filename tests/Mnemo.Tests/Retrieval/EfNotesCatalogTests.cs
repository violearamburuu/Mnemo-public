using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Mnemo.Application.Importing;
using Mnemo.Infrastructure.Importing;
using Mnemo.Infrastructure.Search;
using Mnemo.Tests.Importing;
using Mnemo.Tests.Persistence;

namespace Mnemo.Tests.Retrieval;

public sealed class EfNotesCatalogTests : IAsyncLifetime
{
    private readonly TestDatabase _database = new();
    private readonly TempNotesFolder _notes = new();

    public async Task InitializeAsync()
    {
        _notes.Write("Álgebra/Matrices.md", "# Matrices\n## Suma\nA.\n## Producto\nB.");
        _notes.Write("Álgebra/Determinantes.md", "# Determinantes\n## Definición\nC.");
        _notes.Write("Base de datos/SQL.md", "# SQL\n## SELECT\nD.");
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
    public async Task GetSubjects_ListsSubjectsWithNoteCountsSortedWithAccents()
    {
        var subjects = await new EfNotesCatalog(_database.CreateContext()).GetSubjectsAsync();

        Assert.Equal([("Álgebra", 2), ("Base de datos", 1)], subjects.Select(s => (s.Name, s.NoteCount)));
    }

    [Fact]
    public async Task GetSubject_ListsItsNotesWithChunkCounts()
    {
        var catalog = new EfNotesCatalog(_database.CreateContext());
        var algebra = (await catalog.GetSubjectsAsync()).First();

        var details = await catalog.GetSubjectAsync(algebra.Id);

        Assert.NotNull(details);
        Assert.Equal([("Determinantes", 1), ("Matrices", 2)], details.Notes.Select(n => (n.Title, n.ChunkCount)));
    }

    [Fact]
    public async Task GetNote_ReturnsChunksInReadingOrder()
    {
        var catalog = new EfNotesCatalog(_database.CreateContext());
        var algebra = (await catalog.GetSubjectsAsync()).First();
        var matrices = (await catalog.GetSubjectAsync(algebra.Id))!.Notes.Single(n => n.Title == "Matrices");

        var note = await catalog.GetNoteAsync(matrices.Id);

        Assert.NotNull(note);
        Assert.Equal("Álgebra", note.SubjectName);
        Assert.Equal(["Suma", "Producto"], note.Chunks.Select(c => c.HeadingPath.ToString()));
    }

    [Fact]
    public async Task UnknownIds_ReturnNull()
    {
        var catalog = new EfNotesCatalog(_database.CreateContext());

        Assert.Null(await catalog.GetSubjectAsync(999));
        Assert.Null(await catalog.GetNoteAsync(999));
    }
}
