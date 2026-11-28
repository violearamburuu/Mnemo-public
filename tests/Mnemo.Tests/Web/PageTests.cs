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
    }

    [Fact]
    public async Task ExamPage_ShowsTheExamSetup()
    {
        var html = await _fixture.Client.GetStringAsync("/examen");

        Assert.Contains("Examen de práctica", html);
        Assert.Contains("Machine Learning (2)", html);
        Assert.Contains("Cantidad de preguntas", html);
        Assert.Contains("Generar examen", html);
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

        public async Task DisposeAsync()
        {
            Client.Dispose();
            await _factory.DisposeAsync();
            _notes.Dispose();
        }
    }
}
