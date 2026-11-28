using Microsoft.Extensions.Logging.Abstractions;
using Mnemo.Application.Cards;
using Mnemo.Application.Importing;
using Mnemo.Domain.Cards;
using Mnemo.Infrastructure.Importing;
using Mnemo.Infrastructure.Persistence;
using Mnemo.Tests.Importing;

namespace Mnemo.Tests.Persistence;

public sealed class EfCardStoreTests : IDisposable
{
    private static readonly DateTimeOffset Day1 = new(2026, 11, 1, 12, 0, 0, TimeSpan.Zero);
    private readonly TestDatabase _database = new();
    private readonly TempNotesFolder _notes = new();

    public void Dispose()
    {
        _database.Dispose();
        _notes.Dispose();
    }

    [Fact]
    public async Task GetDeck_ReturnsEachCardWithItsLatestRatingAndReviewCount()
    {
        var (subjectId, chunks) = await ImportAsync();
        var first = await AddCardAsync(subjectId, chunks[0], "¿Sesgo?");
        var second = await AddCardAsync(subjectId, chunks[1], "¿Varianza?");
        await Store().AddReviewAsync(new CardReview(first, CardRating.Forgot, Day1));
        await Store().AddReviewAsync(new CardReview(first, CardRating.Knew, Day1.AddDays(1)));

        var deck = await Store().GetDeckAsync(subjectId);

        var reviewed = deck.Single(card => card.Id == first);
        Assert.Equal(CardRating.Knew, reviewed.LastRating);
        Assert.Equal(Day1.AddDays(1), reviewed.LastReviewedAt);
        Assert.Equal(2, reviewed.ReviewCount);
        var fresh = deck.Single(card => card.Id == second);
        Assert.True(fresh.IsNew);
        Assert.Equal(0, fresh.ReviewCount);
    }

    [Fact]
    public async Task GetDeck_CanBeLimitedToOneNote()
    {
        var (subjectId, chunks) = await ImportAsync();
        await AddCardAsync(subjectId, chunks[0], "¿Sesgo?");
        await AddCardAsync(subjectId, chunks[^1], "¿Bagging?");

        var deck = await Store().GetDeckAsync(subjectId, chunks[^1].NoteId);

        Assert.Equal("¿Bagging?", Assert.Single(deck).Front);
    }

    [Fact]
    public async Task GetFrontsByChunk_GroupsTheFrontsOfTheSubject()
    {
        var (subjectId, chunks) = await ImportAsync();
        await AddCardAsync(subjectId, chunks[0], "¿Uno?");
        await AddCardAsync(subjectId, chunks[0], "¿Dos?");

        var fronts = await Store().GetFrontsByChunkAsync(subjectId);

        Assert.Equal(["¿Uno?", "¿Dos?"], fronts[chunks[0].ChunkId]);
        Assert.False(fronts.ContainsKey(chunks[1].ChunkId));
    }

    [Fact]
    public async Task AddReview_FailsForACardThatDoesNotExist()
    {
        await Assert.ThrowsAsync<CardNotFoundException>(() =>
            Store().AddReviewAsync(new CardReview(999, CardRating.Knew, Day1)));
    }

    [Fact]
    public async Task EditingTheNote_KeepsItsCardsAndTheirHistory()
    {
        var (subjectId, chunks) = await ImportAsync();
        var cardId = await AddCardAsync(subjectId, chunks[0], "¿Sesgo?");
        await Store().AddReviewAsync(new CardReview(cardId, CardRating.Partial, Day1));

        _notes.Write("ML/sesgo.md", "# Sesgo y Varianza\n## Sesgo\nError por supuestos (editado).\n## Varianza\nSensibilidad.");
        await ImportAsync();

        var card = Assert.Single(await Store().GetDeckAsync(subjectId), c => c.Id == cardId);
        Assert.Null(card.SourceChunkId);                 // the old section is gone...
        Assert.Equal(chunks[0].NoteId, card.SourceNoteId); // ...but the note is the same one
        Assert.Equal("Sesgo y Varianza", card.SourceNoteTitle);
        Assert.Equal(CardRating.Partial, card.LastRating);
    }

    [Fact]
    public async Task DeletingTheNote_KeepsItsCardsWithoutLinks()
    {
        var (subjectId, chunks) = await ImportAsync();
        var cardId = await AddCardAsync(subjectId, chunks[^1], "¿Bagging?");

        _notes.Delete("ML/ensembles.md");
        await ImportAsync();

        var card = Assert.Single(await Store().GetDeckAsync(subjectId), c => c.Id == cardId);
        Assert.Null(card.SourceNoteId);
        Assert.Null(card.SourceChunkId);
    }

    private EfCardStore Store() => new(_database.CreateContext());

    private async Task<(int SubjectId, List<(int ChunkId, int NoteId)> Chunks)> ImportAsync()
    {
        if (!File.Exists(Path.Combine(_notes.Root, "ML", "sesgo.md")))
        {
            _notes.Write("ML/sesgo.md", "# Sesgo y Varianza\n## Sesgo\nError por supuestos.\n## Varianza\nSensibilidad.");
            _notes.Write("ML/ensembles.md", "# Ensembles\n## Bagging\nPromedia modelos.");
        }

        var importer = new NotesImporter(_database.CreateContext(), new MarkdownChunker(), TimeProvider.System,
            NullLogger<NotesImporter>.Instance);
        await importer.ImportAsync(_notes.Root);

        using var context = _database.CreateContext();
        var subjectId = context.Subjects.Single().Id;
        var chunks = context.Chunks
            .OrderBy(chunk => chunk.Note!.RelativePath == "ML/ensembles.md")
            .ThenBy(chunk => chunk.Order)
            .Select(chunk => new { chunk.Id, chunk.NoteId })
            .AsEnumerable()
            .Select(chunk => (chunk.Id, chunk.NoteId))
            .ToList();
        return (subjectId, chunks);
    }

    private async Task<int> AddCardAsync(int subjectId, (int ChunkId, int NoteId) source, string front)
    {
        var card = new Card(subjectId, source.NoteId, source.ChunkId, "Sesgo y Varianza", "Sección", front, "Respuesta.", Day1);
        await Store().AddAsync([card]);
        return card.Id;
    }
}
