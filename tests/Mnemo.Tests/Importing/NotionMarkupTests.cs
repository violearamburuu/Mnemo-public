using Mnemo.Application.Importing;

namespace Mnemo.Tests.Importing;

public class NotionMarkupTests
{
    [Fact]
    public void Clean_TurnsAsideCalloutsIntoQuotesAndDropsTheNotionIcon()
    {
        const string markdown = "Antes.\n\n<aside>\n<img src=\"https://app.notion.com/icons/heart-outline_gray.svg\" width=\"40px\" />\n\n" +
            "**Alto nivel:** el core.\n\n</aside>\n\nDespués.";

        var cleaned = NotionMarkup.Clean(markdown);

        Assert.Equal("Antes.\n\n>\n> **Alto nivel:** el core.\n>\n\nDespués.", cleaned);
    }

    [Fact]
    public void Clean_KeepsTheEmojiOfACallout()
    {
        Assert.Equal("> 📝\n>\n> Texto.", NotionMarkup.Clean("<aside>\n📝\n\nTexto.\n</aside>"));
    }

    [Fact]
    public void Clean_RemovesUnderlineTagsButKeepsTheirText()
    {
        Assert.Equal("**UML Import**", NotionMarkup.Clean("<u>**UML Import**</u>"));
    }

    [Fact]
    public void Clean_ReplacesLineBreaksInTablesWithASeparator()
    {
        Assert.Equal("| `400 Bad Request` · `409 Conflict` |", NotionMarkup.Clean("| `400 Bad Request`<br>`409 Conflict` |"));
    }

    [Fact]
    public void Clean_ReplacesLineBreaksOutsideTablesWithNewLines()
    {
        Assert.Equal("uno\ndos", NotionMarkup.Clean("uno<br/>dos"));
    }

    [Fact]
    public void Clean_LeavesCodeBlocksAlone()
    {
        const string markdown = "```csharp\nList<User> users = new();\n<aside>\n<u>x</u><br>\n```";

        Assert.Equal(markdown, NotionMarkup.Clean(markdown));
    }

    [Fact]
    public void Clean_LeavesPlainMarkdownUnchanged()
    {
        const string markdown = "# Título\n\n> 💡 Nota.\n\n| a | b |\n|---|---|\n| 1 | 2 |\n";

        Assert.Equal(markdown, NotionMarkup.Clean(markdown));
    }

    [Fact]
    public void Chunker_UsesTheCleanedText()
    {
        var note = new MarkdownChunker().Split("# Nota\n## Sección\n<aside>\n⚠️\nCuidado.\n</aside>", "fallback");

        var chunk = Assert.Single(note.Chunks);
        Assert.Equal("> ⚠️\n> Cuidado.", chunk.Text);
    }
}
