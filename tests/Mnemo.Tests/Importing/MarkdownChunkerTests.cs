using Mnemo.Application.Importing;

namespace Mnemo.Tests.Importing;

public class MarkdownChunkerTests
{
    private readonly MarkdownChunker _chunker = new();

    [Fact]
    public void Split_UsesFirstH1AsTitleAndBuildsHeadingPaths()
    {
        const string markdown = """
            # Regresión Lineal
            Intro de la nota.
            ## Mínimos cuadrados
            Texto A.
            ### Ecuaciones normales
            Texto B.
            ## Regularización
            Texto C.
            """;

        var note = _chunker.Split(markdown, "fallback");

        Assert.Equal("Regresión Lineal", note.Title);
        Assert.Collection(note.Chunks,
            chunk => { Assert.True(chunk.HeadingPath.IsEmpty); Assert.Equal("Intro de la nota.", chunk.Text); },
            chunk => Assert.Equal("Mínimos cuadrados", chunk.HeadingPath.ToString()),
            chunk => Assert.Equal("Mínimos cuadrados › Ecuaciones normales", chunk.HeadingPath.ToString()),
            chunk => Assert.Equal("Regularización", chunk.HeadingPath.ToString()));
        Assert.Equal([0, 1, 2, 3], note.Chunks.Select(chunk => chunk.Order));
    }

    [Fact]
    public void Split_TreatsLaterH1HeadingsAsParts()
    {
        const string markdown = """
            # Aprendizaje Estadístico
            # Parte 1 — Aprendizaje estadístico
            ## Notación
            Texto.
            # Parte 2 — Regresión lineal
            ## Mínimos cuadrados
            Más texto.
            """;

        var note = _chunker.Split(markdown, "fallback");

        Assert.Equal("Aprendizaje Estadístico", note.Title);
        Assert.Equal(
            ["Parte 1 — Aprendizaje estadístico › Notación", "Parte 2 — Regresión lineal › Mínimos cuadrados"],
            note.Chunks.Select(chunk => chunk.HeadingPath.ToString()));
    }

    [Fact]
    public void Split_IgnoresHashLinesInsideCodeFences()
    {
        const string markdown = """
            # Nota
            ## En código
            ```py
            # polynomial regression of degree 3
            model = make_pipeline()
            ```
            Después del código.
            """;

        var note = _chunker.Split(markdown, "fallback");

        var chunk = Assert.Single(note.Chunks);
        Assert.Equal("En código", chunk.HeadingPath.ToString());
        Assert.Contains("# polynomial regression of degree 3", chunk.Text);
        Assert.Contains("Después del código.", chunk.Text);
    }

    [Fact]
    public void Split_NormalizesWindowsLineEndings()
    {
        var note = _chunker.Split("# Nota\r\n## Sección\r\nLínea 1\r\nLínea 2\r\n", "fallback");

        var chunk = Assert.Single(note.Chunks);
        Assert.Equal("Línea 1\nLínea 2", chunk.Text);
        Assert.DoesNotContain('\r', chunk.Text);
    }

    [Fact]
    public void Split_UsesFallbackTitleWhenThereIsNoH1()
    {
        var note = _chunker.Split("## Sección\nTexto.", "06-sesgo-varianza");

        Assert.Equal("06-sesgo-varianza", note.Title);
        Assert.Equal("Sección", Assert.Single(note.Chunks).HeadingPath.ToString());
    }

    [Fact]
    public void Split_TitleIsNotFirstH1WhenAnotherHeadingComesFirst()
    {
        var note = _chunker.Split("## Antes\nA.\n# Parte\nB.", "fallback");

        Assert.Equal("fallback", note.Title);
        Assert.Equal(["Antes", "Parte"], note.Chunks.Select(chunk => chunk.HeadingPath.ToString()));
    }

    [Fact]
    public void Split_DropsEmptySections()
    {
        var note = _chunker.Split("# Nota\n## Vacía\n\n## Con texto\nHola.", "fallback");

        Assert.Equal("Con texto", Assert.Single(note.Chunks).HeadingPath.ToString());
    }

    [Fact]
    public void Split_KeepsDeeperHeadingsInsideTheText()
    {
        var note = _chunker.Split("# Nota\n## Sección\n#### Detalle\nTexto.", "fallback");

        var chunk = Assert.Single(note.Chunks);
        Assert.Equal("Sección", chunk.HeadingPath.ToString());
        Assert.StartsWith("#### Detalle", chunk.Text);
    }

    [Fact]
    public void Split_EmptyNoteHasTitleAndNoChunks()
    {
        var note = _chunker.Split("# Solo título\n\n", "fallback");

        Assert.Equal("Solo título", note.Title);
        Assert.Empty(note.Chunks);
    }

    [Fact]
    public void Split_SplitsLongSectionsBetweenParagraphs()
    {
        var paragraph = new string('a', 1000);
        var markdown = "# Nota\n## Larga\n" + string.Join("\n\n", Enumerable.Repeat(paragraph, 5));

        var note = _chunker.Split(markdown, "fallback");

        Assert.True(note.Chunks.Count > 1);
        Assert.All(note.Chunks, chunk => Assert.True(chunk.Text.Length <= MarkdownChunker.MaxChunkLength));
        Assert.All(note.Chunks, chunk => Assert.Equal("Larga", chunk.HeadingPath.ToString()));
        Assert.Equal(5, note.Chunks.Sum(chunk => chunk.Text.Split("\n\n").Length));
    }

    [Theory]
    [InlineData("```py\n{0}\n\n{0}\n\n{0}\n```")]
    [InlineData("$$\n{0}\n\n{0}\n\n{0}\n$$")]
    [InlineData("| a | b |\n| --- | --- |\n| {0} | x |\n| {0} | y |\n| {0} | z |")]
    public void Split_NeverCutsInsideCodeMathOrTables(string blockTemplate)
    {
        var filler = new string('x', 900);
        var atomicBlock = string.Format(blockTemplate, filler);
        var markdown = $"# Nota\n## Sección\n{new string('p', 2500)}\n\n{atomicBlock}\n\nFinal.";

        var note = _chunker.Split(markdown, "fallback");

        Assert.Contains(note.Chunks, chunk => chunk.Text.Contains(atomicBlock, StringComparison.Ordinal));
    }

    [Theory]
    [MemberData(nameof(SampleFileNames))]
    public void Split_SampleNotes_ProducesValidChunks(string fileName)
    {
        var note = _chunker.Split(SampleNotes.Read(fileName), Path.GetFileNameWithoutExtension(fileName));

        Assert.False(string.IsNullOrWhiteSpace(note.Title));
        Assert.NotEmpty(note.Chunks);
        Assert.All(note.Chunks, chunk =>
        {
            Assert.False(string.IsNullOrWhiteSpace(chunk.Text));
            Assert.True(chunk.Text.Length <= MarkdownChunker.MaxChunkLength, $"chunk {chunk.Order} is {chunk.Text.Length} chars");
            Assert.DoesNotContain('\r', chunk.Text);
        });
    }

    [Theory]
    [MemberData(nameof(SampleFileNames))]
    public void Split_SampleNotes_LosesNoContent(string fileName)
    {
        var markdown = SampleNotes.Read(fileName);

        var note = _chunker.Split(markdown, "fallback");

        var chunkText = string.Join("\n", note.Chunks.Select(chunk => chunk.Text));
        var headingText = string.Join("\n", note.Chunks.SelectMany(chunk => chunk.HeadingPath.Segments).Append(note.Title));
        var lines = markdown.Replace("\r\n", "\n").Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0);
        Assert.All(lines, line => Assert.True(
            chunkText.Contains(line, StringComparison.Ordinal)
                || headingText.Contains(line.TrimStart('#').Trim(), StringComparison.Ordinal),
            $"lost line: {line}"));
    }

    [Fact]
    public void Split_SampleNote_KeepsPythonCommentInsideTheCodeChunk()
    {
        var note = _chunker.Split(SampleNotes.Read("02-aprendizaje-estadistico-regresion-lineal.md"), "fallback");

        Assert.Equal("Aprendizaje Estadístico y Regresión Lineal", note.Title);
        Assert.DoesNotContain(note.Chunks, chunk => chunk.HeadingPath.Segments.Contains("polynomial regression of degree 3"));
        Assert.Contains(note.Chunks, chunk => chunk.Text.Contains("# polynomial regression of degree 3", StringComparison.Ordinal));
    }

    public static TheoryData<string> SampleFileNames() => SampleNotes.FileNames();
}
