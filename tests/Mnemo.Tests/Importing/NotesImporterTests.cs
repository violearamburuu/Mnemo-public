using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Mnemo.Application.Importing;
using Mnemo.Domain.Exams;
using Mnemo.Infrastructure.Importing;
using Mnemo.Tests.Persistence;

namespace Mnemo.Tests.Importing;

public sealed class NotesImporterTests : IDisposable
{
    private const string NotionId = "1a2b3c4d5e6f7a8b9c0d1e2f3a4b5c6d";
    private readonly TestDatabase _database = new();
    private readonly TempNotesFolder _notes = new();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 11, 28, 15, 0, 0, TimeSpan.Zero));

    public void Dispose()
    {
        _database.Dispose();
        _notes.Dispose();
    }

    [Fact]
    public async Task Import_SkipsHiddenFoldersAndFiles()
    {
        _notes.Write("Redes/Capas.md", "# Capas\n## OSI\nSiete capas.");
        _notes.Write(".uploads/abc/Redes/TCP.md", "# TCP\n## Handshake\nTres pasos.");
        _notes.Write("Redes/._Capas.md", "basura");

        var report = await ImportAsync();

        Assert.Equal(1, report.TotalNotes);
        Assert.Equal(1, report.Subjects);
    }

    [Fact]
    public async Task FirstImport_CreatesSubjectsFromTopLevelFolders()
    {
        _notes.Write($"Theory of Computation {NotionId}/Automatas {NotionId}.md", "# Autómatas\n## AFD\nUn autómata finito.");
        _notes.Write("Theory of Computation/Parte 2/Gramaticas.md", "## Gramáticas\nLibres de contexto.");
        _notes.Write("Machine Learning/06-sesgo.md", "# Sesgo y Varianza\n## Sesgo\nError por supuestos.");
        _notes.Write("suelta.md", "## Nota suelta\nTexto.");
        _notes.Write("Machine Learning/datos.csv", "a,b\n1,2");

        var report = await ImportAsync();

        Assert.Equal(new ImportReport(4, 0, 0, 0, 4, []), report with { FailedFiles = [] });
        using var context = _database.CreateContext();
        var subjects = context.Subjects.Include(s => s.Notes).OrderBy(s => s.Name).ToList();
        Assert.Equal(["General", "Machine Learning", "Theory of Computation", "Theory of Computation"],
            subjects.Select(s => s.Name));
        Assert.Single(subjects.Single(s => s.FolderName == "Machine Learning").Notes);
        var titles = context.Notes.Select(n => n.Title).OrderBy(t => t).ToList();
        Assert.Equal(["Autómatas", "Gramaticas", "Sesgo y Varianza", "suelta"], titles);
        AssertSearchIndexMatchesChunks();
    }

    [Fact]
    public async Task NestedFolders_BelongToTheirTopLevelSubject()
    {
        _notes.Write("Redes/Unidad 1/Capas.md", "## Capas\nOSI.");
        _notes.Write("Redes/Unidad 2/Ruteo/OSPF.md", "## OSPF\nEstado de enlace.");

        await ImportAsync();

        using var context = _database.CreateContext();
        var subject = Assert.Single(context.Subjects.Include(s => s.Notes));
        Assert.Equal("Redes", subject.Name);
        Assert.Equal(2, subject.Notes.Count);
    }

    [Fact]
    public async Task ReImport_WithoutChanges_SkipsEveryFile()
    {
        _notes.Write("ML/a.md", "## A\nUno.");
        _notes.Write("ML/b.md", "## B\nDos.");
        await ImportAsync();
        var chunkIdsBefore = ChunkIds();

        var report = await ImportAsync();

        Assert.Equal((0, 0, 2, 0), (report.Added, report.Updated, report.Unchanged, report.Removed));
        Assert.Equal(chunkIdsBefore, ChunkIds());
        AssertSearchIndexMatchesChunks();
    }

    [Fact]
    public async Task ReImport_LineEndingChangeOnly_CountsAsUnchanged()
    {
        _notes.Write("ML/a.md", "## A\nUno.\nDos.");
        await ImportAsync();
        _notes.Write("ML/a.md", "## A\r\nUno.\r\nDos.");

        var report = await ImportAsync();

        Assert.Equal(1, report.Unchanged);
    }

    [Fact]
    public async Task ReImport_ChangedFile_ReplacesItsChunks()
    {
        _notes.Write("ML/a.md", "# Nota A\n## Viejo\nContenido viejo sobre perceptrones.");
        _notes.Write("ML/b.md", "## B\nOtra nota.");
        await ImportAsync();
        _time.Advance(TimeSpan.FromHours(1));

        _notes.Write("ML/a.md", "# Nota A v2\n## Nuevo\nContenido nuevo sobre redes convolucionales.\n## Extra\nMás.");
        var report = await ImportAsync();

        Assert.Equal((0, 1, 1, 0), (report.Added, report.Updated, report.Unchanged, report.Removed));
        using var context = _database.CreateContext();
        var note = context.Notes.Include(n => n.Chunks).Single(n => n.RelativePath == "ML/a.md");
        Assert.Equal("Nota A v2", note.Title);
        Assert.Equal(_time.GetUtcNow(), note.ImportedAt);
        Assert.Equal(["Nuevo", "Extra"], note.Chunks.OrderBy(c => c.Order).Select(c => c.HeadingPath.ToString()));
        Assert.Empty(SearchIndexMatches("perceptrones"));
        Assert.Single(SearchIndexMatches("convolucionales"));
        AssertSearchIndexMatchesChunks();
    }

    [Fact]
    public async Task ReImport_DeletedFile_RemovesNoteAndEmptySubject()
    {
        _notes.Write("ML/a.md", "## A\nUno.");
        _notes.Write("Redes/b.md", "## B\nDos sobre ruteo.");
        await ImportAsync();

        _notes.Delete("Redes/b.md");
        var report = await ImportAsync();

        Assert.Equal(1, report.Removed);
        Assert.Equal(1, report.Subjects);
        using var context = _database.CreateContext();
        Assert.Equal(["ML/a.md"], context.Notes.Select(n => n.RelativePath));
        Assert.DoesNotContain(context.Subjects, s => s.FolderName == "Redes");
        Assert.Empty(SearchIndexMatches("ruteo"));
        AssertSearchIndexMatchesChunks();
    }

    [Fact]
    public async Task ReImport_EmptySubjectWithExamHistory_IsKept()
    {
        _notes.Write("Redes/b.md", "## B\nDos.");
        await ImportAsync();
        using (var context = _database.CreateContext())
        {
            var subjectId = context.Subjects.Single().Id;
            context.ExamAttempts.Add(new ExamAttempt(subjectId, null, "B", "B", QuestionType.Open,
                "¿Pregunta?", "Respuesta", 50, AnswerVerdict.Partial, "Casi.", _time.GetUtcNow()));
            context.SaveChanges();
        }

        _notes.Delete("Redes/b.md");
        await ImportAsync();

        using var verify = _database.CreateContext();
        Assert.Single(verify.Subjects);
        Assert.Single(verify.ExamAttempts);
    }

    [Fact]
    public async Task SameFileNameInTwoSubjects_AreSeparateNotes()
    {
        _notes.Write("ML/Resumen.md", "## Resumen\nSesgo y varianza.");
        _notes.Write("Redes/Resumen.md", "## Resumen\nCapas y protocolos.");

        await ImportAsync();

        using var context = _database.CreateContext();
        var notes = context.Notes.Include(n => n.Subject).ToList();
        Assert.Equal(2, notes.Count);
        Assert.Equal(2, notes.Select(n => n.SubjectId).Distinct().Count());
        AssertSearchIndexMatchesChunks();
    }

    [Fact]
    public async Task MissingFolder_ThrowsAndKeepsExistingNotes()
    {
        _notes.Write("ML/a.md", "## A\nUno.");
        await ImportAsync();

        await Assert.ThrowsAsync<DirectoryNotFoundException>(() => CreateImporter().ImportAsync(_notes.Root + "-missing"));

        using var context = _database.CreateContext();
        Assert.Single(context.Notes);
    }

    [Fact]
    public async Task SampleNotes_ImportIntoOneSubject()
    {
        foreach (var file in SampleNotes.Files())
        {
            _notes.Write($"Machine Learning/{Path.GetFileName(file)}", File.ReadAllText(file));
        }

        var report = await ImportAsync();

        Assert.Equal(9, report.Added);
        Assert.Equal(1, report.Subjects);
        using var context = _database.CreateContext();
        Assert.True(context.Chunks.Count() > 100);
        Assert.Contains(context.Notes, n => n.Title == "Sesgo y Varianza");
        AssertSearchIndexMatchesChunks();
    }

    private Task<ImportReport> ImportAsync() => CreateImporter().ImportAsync(_notes.Root);

    private NotesImporter CreateImporter() =>
        new(_database.CreateContext(), new MarkdownChunker(), _time, NullLogger<NotesImporter>.Instance);

    private List<int> ChunkIds()
    {
        using var context = _database.CreateContext();
        return context.Chunks.Select(c => c.Id).OrderBy(id => id).ToList();
    }

    private List<long> SearchIndexMatches(string term)
    {
        using var context = _database.CreateContext();
        return context.Database
            .SqlQueryRaw<long>("SELECT rowid AS Value FROM ChunksFts WHERE ChunksFts MATCH {0}", term)
            .ToList();
    }

    /// <summary>Every chunk is indexed exactly once, with its own subject.</summary>
    private void AssertSearchIndexMatchesChunks()
    {
        using var context = _database.CreateContext();
        var expected = context.Chunks
            .Select(c => new IndexRow(c.Id, c.Note!.SubjectId))
            .ToList()
            .OrderBy(row => row.Id);
        var actual = context.Database
            .SqlQueryRaw<IndexRow>("SELECT rowid AS Id, CAST(subject_id AS INTEGER) AS SubjectId FROM ChunksFts")
            .ToList()
            .OrderBy(row => row.Id);
        Assert.Equal(expected, actual);
    }

    private sealed record IndexRow(long Id, long SubjectId);
}
