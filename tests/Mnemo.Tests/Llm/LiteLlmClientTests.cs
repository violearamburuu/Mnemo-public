using System.Net;
using System.Text;
using System.Text.Json;
using Mnemo.Application.Llm;
using Mnemo.Infrastructure.Llm;

namespace Mnemo.Tests.Llm;

public class LiteLlmClientTests
{
    private const string ApiKey = "sk-test-key";
    private static readonly LlmOptions Options = new() { BaseUrl = "http://litellm:4000", ApiKey = ApiKey };

    [Fact]
    public async Task Complete_SendsAnOpenAiChatRequestWithTheTaskModel()
    {
        var handler = new StubHandler(HttpStatusCode.OK, ChatReply("Respuesta"));
        var client = CreateClient(handler);

        var reply = await client.CompleteAsync(new LlmRequest(LlmTask.Answer, "Sos un tutor.", "¿Qué es el sesgo?", ExpectJson: true));

        Assert.Equal("Respuesta", reply);
        Assert.Equal(HttpMethod.Post, handler.Request!.Method);
        Assert.Equal("http://litellm:4000/v1/chat/completions", handler.Request.RequestUri!.ToString());
        Assert.Equal($"Bearer {ApiKey}", handler.Request.Headers.Authorization!.ToString());

        using var body = JsonDocument.Parse(handler.Body!);
        var root = body.RootElement;
        Assert.Equal("mnemo-answer", root.GetProperty("model").GetString());
        Assert.Equal("json_object", root.GetProperty("response_format").GetProperty("type").GetString());
        var messages = root.GetProperty("messages").EnumerateArray().ToList();
        Assert.Equal(["system", "user"], messages.Select(m => m.GetProperty("role").GetString()));
        Assert.Equal("¿Qué es el sesgo?", messages[1].GetProperty("content").GetString());
    }

    [Fact]
    public async Task Complete_WithoutJson_OmitsResponseFormat()
    {
        var handler = new StubHandler(HttpStatusCode.OK, ChatReply("texto"));

        await CreateClient(handler).CompleteAsync(new LlmRequest(LlmTask.Answer, "s", "u"));

        using var body = JsonDocument.Parse(handler.Body!);
        Assert.False(body.RootElement.TryGetProperty("response_format", out _));
    }

    [Fact]
    public async Task Complete_WithCorrection_AddsThePreviousReplyAndTheProblem()
    {
        var handler = new StubHandler(HttpStatusCode.OK, ChatReply("{}"));
        var request = new LlmRequest(LlmTask.Exam, "s", "u", ExpectJson: true,
            PreviousAttempt: new LlmCorrection("{roto", "The reply is not valid JSON."));

        await CreateClient(handler).CompleteAsync(request);

        using var body = JsonDocument.Parse(handler.Body!);
        var messages = body.RootElement.GetProperty("messages").EnumerateArray().ToList();
        Assert.Equal(["system", "user", "assistant", "user"], messages.Select(m => m.GetProperty("role").GetString()));
        Assert.Equal("{roto", messages[2].GetProperty("content").GetString());
        Assert.Contains("The reply is not valid JSON.", messages[3].GetProperty("content").GetString());
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, LlmErrorKind.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden, LlmErrorKind.Forbidden)]
    [InlineData(HttpStatusCode.TooManyRequests, LlmErrorKind.RateLimited)]
    [InlineData(HttpStatusCode.InternalServerError, LlmErrorKind.Unavailable)]
    [InlineData(HttpStatusCode.ServiceUnavailable, LlmErrorKind.Unavailable)]
    [InlineData(HttpStatusCode.GatewayTimeout, LlmErrorKind.Timeout)]
    [InlineData(HttpStatusCode.BadRequest, LlmErrorKind.InvalidResponse)]
    public async Task Complete_MapsErrorStatuses(HttpStatusCode status, LlmErrorKind expected)
    {
        var client = CreateClient(new StubHandler(status, """{"error": {"message": "nope"}}"""));

        var exception = await Assert.ThrowsAsync<LlmException>(() => client.CompleteAsync(new LlmRequest(LlmTask.Answer, "s", "u")));

        Assert.Equal(expected, exception.Kind);
        Assert.Contains(((int)status).ToString(), exception.Message);
    }

    [Theory]
    [InlineData("""{"choices": []}""")]
    [InlineData("""{"choices": [{"message": {"role": "assistant", "content": "  "}}]}""")]
    [InlineData("<html>proxy error</html>")]
    public async Task Complete_EmptyOrUnreadableReply_IsInvalidResponse(string body)
    {
        var client = CreateClient(new StubHandler(HttpStatusCode.OK, body));

        var exception = await Assert.ThrowsAsync<LlmException>(() => client.CompleteAsync(new LlmRequest(LlmTask.Answer, "s", "u")));

        Assert.Equal(LlmErrorKind.InvalidResponse, exception.Kind);
    }

    [Fact]
    public async Task Complete_WithoutApiKey_FailsWithoutCallingTheNetwork()
    {
        var handler = new StubHandler(HttpStatusCode.OK, ChatReply("x"));
        var client = new LiteLlmClient(new HttpClient(handler) { BaseAddress = new Uri("http://litellm:4000/") },
            Options with { ApiKey = "" });

        var exception = await Assert.ThrowsAsync<LlmException>(() => client.CompleteAsync(new LlmRequest(LlmTask.Answer, "s", "u")));

        Assert.Equal(LlmErrorKind.NotConfigured, exception.Kind);
        Assert.Null(handler.Request);
    }

    [Fact]
    public async Task Complete_ConnectionFailure_IsUnavailable()
    {
        var client = CreateClient(new StubHandler(new HttpRequestException("connection refused")));

        var exception = await Assert.ThrowsAsync<LlmException>(() => client.CompleteAsync(new LlmRequest(LlmTask.Answer, "s", "u")));

        Assert.Equal(LlmErrorKind.Unavailable, exception.Kind);
    }

    [Fact]
    public async Task Complete_SlowGateway_IsTimeout()
    {
        var handler = new StubHandler(HttpStatusCode.OK, ChatReply("tarde"), delay: TimeSpan.FromSeconds(5));
        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://litellm:4000/"),
            Timeout = TimeSpan.FromMilliseconds(100),
        };

        var exception = await Assert.ThrowsAsync<LlmException>(
            () => new LiteLlmClient(httpClient, Options).CompleteAsync(new LlmRequest(LlmTask.Answer, "s", "u")));

        Assert.Equal(LlmErrorKind.Timeout, exception.Kind);
    }

    private static LiteLlmClient CreateClient(StubHandler handler) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("http://litellm:4000/") }, Options);

    private static string ChatReply(string content) =>
        JsonSerializer.Serialize(new { choices = new[] { new { message = new { role = "assistant", content } } } });

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _status;
        private readonly string _body = string.Empty;
        private readonly Exception? _exception;
        private readonly TimeSpan _delay;

        public StubHandler(HttpStatusCode status, string body, TimeSpan delay = default)
        {
            _status = status;
            _body = body;
            _delay = delay;
        }

        public StubHandler(Exception exception)
        {
            _exception = exception;
        }

        public HttpRequestMessage? Request { get; private set; }
        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            Body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            if (_exception is not null)
            {
                throw _exception;
            }

            if (_delay > TimeSpan.Zero)
            {
                await Task.Delay(_delay, cancellationToken);
            }

            return new HttpResponseMessage(_status) { Content = new StringContent(_body, Encoding.UTF8, "application/json") };
        }
    }
}
