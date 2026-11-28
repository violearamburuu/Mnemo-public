using Mnemo.Domain.Notes;

namespace Mnemo.Tests.Domain;

public class NoteTests
{
    private static readonly DateTimeOffset FirstImport = new(2026, 11, 28, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void ReplaceContent_SwapsAllChunksAndUpdatesHash()
    {
        var note = new Note(subjectId: 1, "Sesgo y Varianza", "Machine Learning/06.md", "hash-1", FirstImport);
        note.ReplaceContent("Sesgo y Varianza", "hash-1", [new Chunk(0, new HeadingPath(["Sesgo"]), "viejo")], FirstImport);

        var secondImport = FirstImport.AddDays(1);
        note.ReplaceContent("Sesgo y Varianza (v2)", "hash-2",
            [new Chunk(0, new HeadingPath(["Sesgo"]), "nuevo"), new Chunk(1, new HeadingPath(["Varianza"]), "más")],
            secondImport);

        Assert.Equal("hash-2", note.ContentHash);
        Assert.Equal("Sesgo y Varianza (v2)", note.Title);
        Assert.Equal(secondImport, note.ImportedAt);
        Assert.Equal(["nuevo", "más"], note.Chunks.Select(chunk => chunk.Text));
    }

    [Fact]
    public void Chunk_RejectsEmptyText()
    {
        Assert.Throws<ArgumentException>(() => new Chunk(0, HeadingPath.Empty, "   "));
    }
}
