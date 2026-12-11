using System.Net;
using System.Text;
using Mnemo.Application.Llm;
using Mnemo.Infrastructure.Llm;

namespace Mnemo.Tests.Llm;

public class LlmKeyTesterTests
{
    private static readonly LlmProviderOptions Gemini = new()
    {
        Name = "Gemini",
        BaseUrl = "https://gemini.example/v1beta/openai",
        ApiKey = "gemini-key",
        AnswerModel = "gemini-flash",
        ExamModel = "gemini-flash",
    };

    [Fact]
    public async Task FindProblem_ProviderAnswers_IsNull()
    {
        var handler = new Handler(HttpStatusCode.OK, """{"choices": [{"message": {"role": "assistant", "content": "ok"}}]}""");

        var problem = await new LlmKeyTester(new Factory(handler)).FindProblemAsync(Gemini);

        Assert.Null(problem);
        Assert.Equal("https://gemini.example/v1beta/openai/chat/completions", handler.RequestUri!.ToString());
        Assert.Equal("Bearer gemini-key", handler.Authorization);
    }

    [Fact]
    public async Task FindProblem_WrongKey_IsUnauthorized()
    {
        var problem = await new LlmKeyTester(new Factory(new Handler(HttpStatusCode.Unauthorized, "{}"))).FindProblemAsync(Gemini);

        Assert.Equal(LlmErrorKind.Unauthorized, problem);
    }

    [Fact]
    public async Task FindProblem_BrokenPreset_IsMisconfiguredWithoutCallingTheNetwork()
    {
        var handler = new Handler(HttpStatusCode.OK, "{}");

        var problem = await new LlmKeyTester(new Factory(handler)).FindProblemAsync(Gemini with { BaseUrl = "" });

        Assert.Equal(LlmErrorKind.Misconfigured, problem);
        Assert.Null(handler.RequestUri);
    }

    private sealed class Factory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private sealed class Handler(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public Uri? RequestUri { get; private set; }
        public string? Authorization { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestUri = request.RequestUri;
            Authorization = request.Headers.Authorization?.ToString();
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") });
        }
    }
}
