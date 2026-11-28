namespace Mnemo.Domain.Notes;

/// <summary>
/// The headings above a chunk, from the outermost one in, e.g.
/// "Aprendizaje Estadístico › Parte 2 — Regresión lineal › Mínimos cuadrados". Used in citations.
/// </summary>
public sealed record HeadingPath
{
    public const string Separator = " › ";

    public static readonly HeadingPath Empty = new([]);

    public HeadingPath(IEnumerable<string> segments)
    {
        ArgumentNullException.ThrowIfNull(segments);
        Segments = segments
            .Select(segment => segment.Trim())
            .Where(segment => segment.Length > 0)
            .ToArray();
    }

    public IReadOnlyList<string> Segments { get; }

    public bool IsEmpty => Segments.Count == 0;

    /// <summary>The innermost heading, or an empty string.</summary>
    public string Last => IsEmpty ? string.Empty : Segments[^1];

    public static HeadingPath Parse(string value) =>
        new(value.Split(Separator, StringSplitOptions.RemoveEmptyEntries));

    public override string ToString() => string.Join(Separator, Segments);

    // Records compare collections by reference; compare the segments instead.
    public bool Equals(HeadingPath? other) =>
        other is not null && Segments.SequenceEqual(other.Segments, StringComparer.Ordinal);

    public override int GetHashCode() => ToString().GetHashCode(StringComparison.Ordinal);
}
