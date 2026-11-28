using Microsoft.EntityFrameworkCore;
using Mnemo.Domain.Exams;
using Mnemo.Domain.Notes;
using Mnemo.Domain.Subjects;

namespace Mnemo.Tests.Persistence;

public sealed class MnemoDbContextTests : IDisposable
{
    private static readonly DateTimeOffset ImportTime = new(2026, 11, 28, 12, 0, 0, TimeSpan.FromHours(-3));
    private readonly TestDatabase _database = new();

    public void Dispose() => _database.Dispose();

    [Fact]
    public void Migrations_CreateAllTablesIncludingFullTextIndex()
    {
        using var context = _database.CreateContext();

        var tables = context.Database
            .SqlQueryRaw<string>("SELECT name AS Value FROM sqlite_master WHERE type = 'table'")
            .ToList();

        Assert.Contains("Subjects", tables);
        Assert.Contains("Notes", tables);
        Assert.Contains("Chunks", tables);
        Assert.Contains("ExamAttempts", tables);
        Assert.Contains("Cards", tables);
        Assert.Contains("CardReviews", tables);
        Assert.Contains("ChunksFts", tables);
        Assert.Empty(context.Database.GetPendingMigrations());
    }

    [Fact]
    public void SubjectWithNotesAndChunks_RoundTrips()
    {
        var noteId = SaveNoteWithChunks();

        using var context = _database.CreateContext();
        var note = context.Notes.Include(n => n.Chunks).Include(n => n.Subject).Single(n => n.Id == noteId);

        Assert.Equal("Machine Learning", note.Subject!.Name);
        Assert.Equal(ImportTime, note.ImportedAt);
        Assert.Equal(
            ["Sesgo", "Sesgo › Definición"],
            note.Chunks.OrderBy(chunk => chunk.Order).Select(chunk => chunk.HeadingPath.ToString()));
    }

    [Fact]
    public void DeletingANote_DeletesItsChunks()
    {
        var noteId = SaveNoteWithChunks();

        using (var context = _database.CreateContext())
        {
            context.Notes.Remove(context.Notes.Single(n => n.Id == noteId));
            context.SaveChanges();
        }

        using var verify = _database.CreateContext();
        Assert.Empty(verify.Chunks);
    }

    [Fact]
    public void DeletingAChunk_KeepsTheExamAttemptWithoutItsLink()
    {
        var noteId = SaveNoteWithChunks();
        int attemptId;
        using (var context = _database.CreateContext())
        {
            var chunk = context.Chunks.First(c => c.NoteId == noteId);
            var subjectId = context.Notes.Single(n => n.Id == noteId).SubjectId;
            var attempt = new ExamAttempt(subjectId, chunk.Id, "Sesgo y Varianza", "Sesgo", QuestionType.Open,
                "¿Qué es el sesgo?", "No sé", 0, AnswerVerdict.Incorrect, "Repasá la definición.", ImportTime);
            context.ExamAttempts.Add(attempt);
            context.SaveChanges();
            attemptId = attempt.Id;

            context.Notes.Remove(context.Notes.Single(n => n.Id == noteId));
            context.SaveChanges();
        }

        using var verify = _database.CreateContext();
        var saved = verify.ExamAttempts.Single(a => a.Id == attemptId);
        Assert.Null(saved.SourceChunkId);
        Assert.Equal("Sesgo y Varianza", saved.SourceNoteTitle);
    }

    [Fact]
    public void FolderName_IsUniquePerSubject()
    {
        using var context = _database.CreateContext();
        context.Subjects.Add(new Subject("Machine Learning", "Machine Learning"));
        context.Subjects.Add(new Subject("Machine Learning (copia)", "Machine Learning"));

        Assert.Throws<DbUpdateException>(() => context.SaveChanges());
    }

    [Fact]
    public void FullTextIndex_IgnoresAccentsAndCase()
    {
        using var context = _database.CreateContext();
        context.Database.ExecuteSqlRaw(
            "INSERT INTO ChunksFts (rowid, heading, text, subject_id) VALUES (1, 'Regresión Lineal', 'Mínimos cuadrados y PREDICCIÓN', 7)");

        var matches = context.Database
            .SqlQueryRaw<long>("SELECT rowid AS Value FROM ChunksFts WHERE ChunksFts MATCH 'regresion AND prediccion'")
            .ToList();

        Assert.Equal([1L], matches);
    }

    private int SaveNoteWithChunks()
    {
        using var context = _database.CreateContext();
        var subject = new Subject("Machine Learning", "Machine Learning");
        context.Subjects.Add(subject);
        context.SaveChanges();

        var note = new Note(subject.Id, "Sesgo y Varianza", "Machine Learning/06-sesgo-varianza.md", "hash", ImportTime);
        note.ReplaceContent("Sesgo y Varianza", "hash",
            [new Chunk(0, new HeadingPath(["Sesgo"]), "Texto"), new Chunk(1, new HeadingPath(["Sesgo", "Definición"]), "Más")],
            ImportTime);
        context.Notes.Add(note);
        context.SaveChanges();
        return note.Id;
    }
}
