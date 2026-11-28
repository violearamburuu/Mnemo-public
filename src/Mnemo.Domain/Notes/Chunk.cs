namespace Mnemo.Domain.Notes;

/// <summary>A section of a note under one heading: the unit that is searched, cited and quizzed.</summary>
public class Chunk
{
    // Required by EF Core.
    private Chunk()
    {
        HeadingPath = HeadingPath.Empty;
        Text = string.Empty;
    }

    public Chunk(int order, HeadingPath headingPath, string text)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(order);
        ArgumentNullException.ThrowIfNull(headingPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        Order = order;
        HeadingPath = headingPath;
        Text = text;
    }

    public int Id { get; private set; }
    public int NoteId { get; private set; }
    public Note? Note { get; private set; }

    /// <summary>Position of the chunk inside its note, starting at 0.</summary>
    public int Order { get; private set; }

    public HeadingPath HeadingPath { get; private set; }

    /// <summary>The section's Markdown, without its own heading line.</summary>
    public string Text { get; private set; }
}
