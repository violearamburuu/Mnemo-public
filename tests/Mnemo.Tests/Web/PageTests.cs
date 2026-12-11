using Microsoft.Extensions.DependencyInjection;
using Mnemo.Application.Browsing;
using Mnemo.Infrastructure.Llm;
using Mnemo.Tests.Importing;

namespace Mnemo.Tests.Web;

/// <summary>
/// The first, server-rendered HTML of each page, with two subjects imported.
/// The interactive parts (buttons, LLM calls) run over the Blazor circuit and are covered by the service tests.
/// </summary>
public sealed class PageTests : IClassFixture<PageTests.Fixture>
{
    private readonly Fixture _fixture;

    public PageTests(Fixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task AskPage_ShowsTheSubjectPickerAndQuestionBox()
    {
        var html = await _fixture.Client.GetStringAsync("/");

        Assert.Contains("Preguntale a tus apuntes", html);
        Assert.Contains("Machine Learning (2)", html);
        Assert.Contains("Redes (1)", html);
        Assert.Contains("Tu pregunta", html);
        Assert.DoesNotContain("Elegí una materia", html); // a subject is preselected on the server
    }

    [Fact]
    public async Task ExamPage_ShowsTheExamSetup()
    {
        var html = await _fixture.Client.GetStringAsync("/examen");

        Assert.Contains("Examen de práctica", html);
        Assert.Contains("Machine Learning (2)", html);
        Assert.Contains("Cantidad de preguntas", html);
        Assert.Contains("Ensembles</option>", html); // the first subject is preselected and its notes are listed
        Assert.Contains("Generar examen", html);
    }

    [Fact]
    public async Task CardsPage_ShowsTheEmptyDeckAndTheCreateButton()
    {
        var html = await _fixture.Client.GetStringAsync("/tarjetas");

        Assert.Contains("Tarjetas", html);
        Assert.Contains("Machine Learning (2)", html);
        Assert.Contains("Ensembles</option>", html);
        Assert.Contains("Todavía no hay tarjetas acá", html);
        Assert.Contains("Crear 10 tarjetas", html);
        Assert.DoesNotContain(">Repasar", html);
    }

    [Fact]
    public async Task SettingsPage_ShowsBothKeysAndOnlyTheEndOfASavedKey()
    {
        var keyStore = _fixture.Service<LlmKeyStore>();
        keyStore.Save(new LlmKeys("gemini-secret-key-wxyz", ""));
        try
        {
            var html = await _fixture.Client.GetStringAsync("/configuracion");

            Assert.Contains("Configuración", html);
            Assert.Contains("Gemini", html);
            Assert.Contains("Groq", html);
            Assert.Contains("…wxyz", html);
            Assert.Contains("Sin clave guardada.", html);
            Assert.DoesNotContain("gemini-secret-key", html);
            Assert.DoesNotContain("Este servidor ya tiene la IA configurada", html);
        }
        finally
        {
            keyStore.Save(LlmKeys.None);
        }
    }

    [Fact]
    public async Task EveryPage_LinksToTheSettings()
    {
        var html = await _fixture.Client.GetStringAsync("/");

        Assert.Contains("href=\"configuracion\"", html);
    }

    [Fact]
    public async Task EveryPage_TellsMnemoJsWhereMermaidIs_AndTheFileIsServed()
    {
        var html = await _fixture.Client.GetStringAsync("/");

        var match = System.Text.RegularExpressions.Regex.Match(html, "data-mermaid-src=\"([^\"]+)\"");
        Assert.True(match.Success, "mnemo.js script tag has no data-mermaid-src");
        var response = await _fixture.Client.GetAsync("/" + match.Groups[1].Value.TrimStart('/'));
        Assert.True(response.IsSuccessStatusCode, $"{match.Groups[1].Value} returned {(int)response.StatusCode}");
    }

    [Fact]
    public async Task EveryPage_HasTheCardsTab()
    {
        var html = await _fixture.Client.GetStringAsync("/");

        Assert.Contains("href=\"tarjetas\"", html);
    }

    [Fact]
    public async Task NotesPage_ListsSubjectsAndTheImportButton()
    {
        var html = await _fixture.Client.GetStringAsync("/apuntes");

        Assert.Contains("Tus apuntes", html);
        Assert.Contains("Importar ahora", html);
        Assert.Contains("Machine Learning", html);
        Assert.Contains("2 notas", html);
        Assert.Contains("1 nota<", html);
    }

    [Fact]
    public async Task SubjectPage_ListsItsNotes()
    {
        var subject = (await _fixture.CatalogAsync(c => c.GetSubjectsAsync())).Single(s => s.Name == "Machine Learning");

        var html = await _fixture.Client.GetStringAsync($"/apuntes/{subject.Id}");

        Assert.Contains("Ensembles", html);
        Assert.Contains("Sesgo y Varianza", html);
        Assert.Contains("2 secciones", html);
        Assert.DoesNotContain("Ruteo", html);
    }

    [Fact]
    public async Task NotePage_ShowsEachChunkWithAnAnchorAndMath()
    {
        var subject = (await _fixture.CatalogAsync(c => c.GetSubjectsAsync())).Single(s => s.Name == "Machine Learning");
        var details = await _fixture.CatalogAsync(c => c.GetSubjectAsync(subject.Id));
        var noteSummary = details!.Notes.Single(n => n.Title == "Sesgo y Varianza");
        var note = await _fixture.CatalogAsync(c => c.GetNoteAsync(noteSummary.Id));

        var html = await _fixture.Client.GetStringAsync($"/apuntes/nota/{note!.Id}");

        Assert.Contains($"id=\"chunk-{note.Chunks[0].Id}\"", html);
        Assert.Contains(@"<span class=""math"">\(b\)</span>", html);
        Assert.Contains("Varianza", html);
    }

    [Fact]
    public async Task Pages_LinkTheHomeScreenManifestAndIcon()
    {
        var html = await _fixture.Client.GetStringAsync("/");

        Assert.Contains("<link rel=\"manifest\" href=\"manifest.webmanifest\"", html);
        Assert.Contains("rel=\"apple-touch-icon\"", html);
        Assert.Contains("apple-mobile-web-app-capable", html);
    }

    [Theory]
    [InlineData("/apuntes/999", "No existe esa materia.")]
    [InlineData("/apuntes/nota/999", "No existe esa nota.")]
    public async Task UnknownIds_ShowAFriendlyMessage(string path, string message)
    {
        var html = await _fixture.Client.GetStringAsync(path);

        Assert.Contains(message, html);
    }

    public sealed class Fixture : IAsyncLifetime
    {
        private readonly MnemoWebApplicationFactory _factory = new();
        private readonly TempNotesFolder _notes = new();

        public HttpClient Client { get; private set; } = null!;

        public async Task InitializeAsync()
        {
            _notes.Write("Machine Learning/Sesgo.md", "# Sesgo y Varianza\n## Sesgo\nEl sesgo es $b$.\n## Varianza\nLa varianza.");
            _notes.Write("Machine Learning/Ensembles.md", "# Ensembles\n## Bagging\nPromedia modelos.");
            _notes.Write("Redes/Ruteo.md", "# Ruteo\n## OSPF\nEstado de enlace.");
            Client = _factory.CreateClient();
            await _factory.ImportNotesAsync(_notes.Root);
        }

        public T Service<T>() where T : notnull => _factory.Services.GetRequiredService<T>();

        public async Task<T> CatalogAsync<T>(Func<INotesCatalog, Task<T>> query)
        {
            await using var scope = _factory.Services.CreateAsyncScope();
            return await query(scope.ServiceProvider.GetRequiredService<INotesCatalog>());
        }

        public async Task DisposeAsync()
        {
            Client.Dispose();
            await _factory.DisposeAsync();
            _notes.Dispose();
        }
    }
}
