using Mnemo.Domain.Notes;

namespace Mnemo.Application.Retrieval;

/// <summary>A search hit, with what's needed to show it and cite it.</summary>
public sealed record RetrievedChunk(
    int ChunkId,
    int NoteId,
    int SubjectId,
    string NoteTitle,
    HeadingPath HeadingPath,
    string Text);
