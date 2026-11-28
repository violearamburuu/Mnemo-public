using Mnemo.Application.Retrieval;

namespace Mnemo.Application.Exams;

/// <summary>
/// Picks the chunks an exam asks about. An exam has no search query, so instead of "most relevant"
/// it spreads the questions over different topics: chunks are grouped by note and top-level heading,
/// and each question comes from a different group until every group has been used.
/// </summary>
public sealed class ExamChunkSampler(Random random)
{
    /// <summary>Shorter chunks (a single line, a lone formula) rarely make a good question.</summary>
    public const int MinUsefulLength = 150;

    /// <returns>Exactly <paramref name="count"/> chunks; chunks repeat only when there are fewer than that.</returns>
    public IReadOnlyList<RetrievedChunk> Pick(IReadOnlyList<RetrievedChunk> chunks, int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);
        if (chunks.Count == 0)
        {
            return [];
        }

        var useful = chunks.Where(chunk => chunk.Text.Length >= MinUsefulLength).ToList();
        var candidates = useful.Count > 0 ? useful : chunks.ToList();

        var groups = candidates
            .GroupBy(chunk => (chunk.NoteId, Topic: chunk.HeadingPath.Segments.FirstOrDefault() ?? string.Empty))
            .Select(group => Shuffle(group.ToList()))
            .ToList();
        groups = Shuffle(groups);

        var picked = new List<RetrievedChunk>(count);
        var round = 0;
        while (picked.Count < count)
        {
            foreach (var group in groups)
            {
                if (picked.Count == count)
                {
                    break;
                }

                // Round 0 takes one chunk per group, round 1 a second one, and so on (wrapping around).
                picked.Add(group[round % group.Count]);
            }

            round++;
        }

        return picked;
    }

    private List<T> Shuffle<T>(List<T> items)
    {
        var shuffled = items.ToArray();
        random.Shuffle(shuffled);
        return [.. shuffled];
    }
}
