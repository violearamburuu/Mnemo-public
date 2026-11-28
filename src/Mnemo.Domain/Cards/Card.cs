namespace Mnemo.Domain.Cards;

/// <summary>
/// A quiz card written from one section of a note: a question on the front, the answer on the back.
/// Like <see cref="Exams.ExamAttempt"/>, the source is kept as links (cleared when the note or chunk is
/// re-imported away) and as text, so a card and its review history survive edits to the notes.
/// </summary>
public class Card
{
    public const int MaxFrontLength = 500;
    public const int MaxBackLength = 2000;

    // Required by EF Core.
    private Card()
    {
        Front = string.Empty;
        Back = string.Empty;
        SourceNoteTitle = string.Empty;
        SourceHeading = string.Empty;
    }

    public Card(
        int subjectId,
        int? sourceNoteId,
        int? sourceChunkId,
        string sourceNoteTitle,
        string sourceHeading,
        string front,
        string back,
        DateTimeOffset createdAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(front);
        ArgumentException.ThrowIfNullOrWhiteSpace(back);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(front.Length, MaxFrontLength, nameof(front));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(back.Length, MaxBackLength, nameof(back));

        SubjectId = subjectId;
        SourceNoteId = sourceNoteId;
        SourceChunkId = sourceChunkId;
        SourceNoteTitle = sourceNoteTitle ?? string.Empty;
        SourceHeading = sourceHeading ?? string.Empty;
        Front = front;
        Back = back;
        CreatedAt = createdAt;
    }

    public int Id { get; private set; }
    public int SubjectId { get; private set; }

    /// <summary>The note the card came from; used to study one topic. Null once the note is deleted.</summary>
    public int? SourceNoteId { get; private set; }

    /// <summary>The section the card came from, for the "see in your notes" link. Null once it is re-imported away.</summary>
    public int? SourceChunkId { get; private set; }

    public string SourceNoteTitle { get; private set; }
    public string SourceHeading { get; private set; }

    /// <summary>The question (Markdown, may contain LaTeX).</summary>
    public string Front { get; private set; }

    /// <summary>The answer (Markdown, may contain LaTeX).</summary>
    public string Back { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
}
