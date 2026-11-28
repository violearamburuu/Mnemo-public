using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Mnemo.Application.Importing;
using Mnemo.Application.Retrieval;
using Mnemo.Infrastructure.Importing;
using Mnemo.Infrastructure.Search;
using Mnemo.Tests.Importing;
using Mnemo.Tests.Persistence;

namespace Mnemo.Tests.Retrieval;

/// <summary>
/// Searches over the real sample notes (subject "Machine Learning") plus a second subject
/// that deliberately uses some of the same words.
/// </summary>
public sealed class Fts5ChunkRetrieverTests : IAsyncLifetime
{
    private readonly TestDatabase _database = new();
    private readonly TempNotesFolder _notes = new();
    private int _machineLearningId;
    private int _networksId;
    private int _forestsId;

    public async Task InitializeAsync()
    {
        foreach (var file in SampleNotes.Files())
        {
            _notes.Write($"Machine Learning/{Path.GetFileName(file)}", File.ReadAllText(file));
        }

        _notes.Write("Bosques/Uno.md", "## Uno\nEn el parque hay un árbol viejo.");
        _notes.Write("Bosques/Muchos.md", "## Muchos\nEn el bosque crecen muchos árboles.");
        _notes.Write("Redes/Ruteo.md", "# Ruteo\n## Sesgo en las rutas\nEl sesgo del algoritmo de ruteo prefiere rutas cortas.");

        var importer = new NotesImporter(_database.CreateContext(), new MarkdownChunker(),
            new FakeTimeProvider(), NullLogger<NotesImporter>.Instance);
        await importer.ImportAsync(_notes.Root);

        using var context = _database.CreateContext();
        _machineLearningId = context.Subjects.Single(s => s.FolderName == "Machine Learning").Id;
        _networksId = context.Subjects.Single(s => s.FolderName == "Redes").Id;
        _forestsId = context.Subjects.Single(s => s.FolderName == "Bosques").Id;
    }

    public Task DisposeAsync()
    {
        _database.Dispose();
        _notes.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task Search_FindsTheNoteAboutTheTopic()
    {
        var results = await SearchAsync(_machineLearningId, "¿Qué es el sesgo?");

        Assert.NotEmpty(results);
        Assert.Equal("Sesgo y Varianza", results[0].NoteTitle);
    }

    [Fact]
    public async Task Search_WithoutAccents_MatchesAccentedNotes()
    {
        var results = await SearchAsync(_machineLearningId, "regresion logistica");

        Assert.NotEmpty(results);
        Assert.StartsWith("Regresión Logística", results[0].NoteTitle);
    }

    [Fact]
    public async Task Search_SingularFindsPluralAndBack()
    {
        var singular = await SearchAsync(_forestsId, "árbol");
        var plural = await SearchAsync(_forestsId, "arboles");

        Assert.Equal(["Muchos", "Uno"], singular.Select(chunk => chunk.NoteTitle).Order());
        Assert.Equal(["Muchos", "Uno"], plural.Select(chunk => chunk.NoteTitle).Order());
    }

    [Fact]
    public async Task Search_NeverReturnsChunksFromAnotherSubject()
    {
        var machineLearning = await SearchAsync(_machineLearningId, "sesgo del algoritmo de ruteo");
        var networks = await SearchAsync(_networksId, "sesgo");

        Assert.NotEmpty(machineLearning);
        Assert.All(machineLearning, chunk => Assert.Equal(_machineLearningId, chunk.SubjectId));
        Assert.DoesNotContain(machineLearning, chunk => chunk.NoteTitle == "Ruteo");
        var networkChunk = Assert.Single(networks);
        Assert.Equal("Ruteo", networkChunk.NoteTitle);
    }

    [Fact]
    public async Task Search_ReturnsCitationDetails()
    {
        var results = await SearchAsync(_networksId, "rutas cortas");

        var chunk = Assert.Single(results);
        Assert.Equal("Sesgo en las rutas", chunk.HeadingPath.ToString());
        Assert.Contains("rutas cortas", chunk.Text);
    }

    [Fact]
    public async Task Search_RespectsTheLimit()
    {
        var results = await SearchAsync(_machineLearningId, "modelo datos error entrenamiento", limit: 3);

        Assert.Equal(3, results.Count);
    }

    [Theory]
    [InlineData("¿qué es eso?")]
    [InlineData("zzzxyq")]
    public async Task Search_ReturnsNothingWhenNothingMatches(string question)
    {
        Assert.Empty(await SearchAsync(_machineLearningId, question));
    }

    [Fact]
    public async Task Search_UnknownSubject_ReturnsNothing()
    {
        Assert.Empty(await SearchAsync(subjectId: 9999, "sesgo"));
    }

    [Fact]
    public async Task Search_SpecialCharactersDoNotBreakTheQuery()
    {
        var results = await SearchAsync(_machineLearningId, "\"sesgo*\" AND (varianza) NOT -bias ^col: {x} NEAR(");

        Assert.NotEmpty(results);
    }

    private Task<IReadOnlyList<RetrievedChunk>> SearchAsync(int subjectId, string question, int limit = IChunkRetriever.DefaultLimit) =>
        new Fts5ChunkRetriever(_database.CreateContext()).SearchAsync(subjectId, question, limit);
}
