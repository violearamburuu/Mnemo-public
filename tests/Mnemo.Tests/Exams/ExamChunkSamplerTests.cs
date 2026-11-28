using Mnemo.Application.Exams;
using static Mnemo.Tests.Exams.ExamTestData;

namespace Mnemo.Tests.Exams;

public class ExamChunkSamplerTests
{
    private readonly ExamChunkSampler _sampler = new(new Random(42));

    [Fact]
    public void Pick_SpreadsQuestionsOverDifferentTopics()
    {
        var chunks = new[]
        {
            Chunk(1, noteId: 1, topic: "Sesgo"), Chunk(2, noteId: 1, topic: "Sesgo"), Chunk(3, noteId: 1, topic: "Sesgo"),
            Chunk(4, noteId: 1, topic: "Varianza"), Chunk(5, noteId: 2, topic: "Bagging"), Chunk(6, noteId: 2, topic: "Boosting"),
        };

        var picked = _sampler.Pick(chunks, 4);

        Assert.Equal(4, picked.Count);
        Assert.Equal(4, picked.Select(c => (c.NoteId, c.HeadingPath.Segments[0])).Distinct().Count());
    }

    [Fact]
    public void Pick_PrefersChunksLongEnoughToAskAbout()
    {
        var chunks = new[] { Chunk(1, length: 40), Chunk(2, length: 400), Chunk(3, topic: "Otro", length: 20) };

        var picked = _sampler.Pick(chunks, 1);

        Assert.Equal(2, Assert.Single(picked).ChunkId);
    }

    [Fact]
    public void Pick_UsesShortChunksWhenThereIsNothingElse()
    {
        var picked = _sampler.Pick([Chunk(1, length: 40)], 1);

        Assert.Equal(1, Assert.Single(picked).ChunkId);
    }

    [Fact]
    public void Pick_RepeatsChunksOnlyWhenThereAreTooFew()
    {
        var chunks = new[] { Chunk(1), Chunk(2, topic: "Otro") };

        var picked = _sampler.Pick(chunks, 5);

        Assert.Equal(5, picked.Count);
        Assert.Equal([1, 2], picked.Take(2).Select(c => c.ChunkId).Order());
    }

    [Fact]
    public void Pick_NoChunks_ReturnsEmpty()
    {
        Assert.Empty(_sampler.Pick([], 3));
    }
}
