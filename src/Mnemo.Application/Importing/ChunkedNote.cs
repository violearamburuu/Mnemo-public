using Mnemo.Domain.Notes;

namespace Mnemo.Application.Importing;

/// <summary>A note split into chunks, ready to be stored.</summary>
public sealed record ChunkedNote(string Title, IReadOnlyList<Chunk> Chunks);
