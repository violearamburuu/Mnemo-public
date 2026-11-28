using Mnemo.Application.Llm;

namespace Mnemo.Tests.Llm;

public class StructuredLlmCallerTests
{
    private static readonly LlmRequest Request = new("mnemo-answer", "system", "user");

    [Fact]
    public async Task ValidReply_IsParsedOnTheFirstCall()
    {
        var client = new FakeLlmClient().Reply("""{"found": true, "answer_text": "Hola", "numbers": [1, 2]}""");

        var result = await new StructuredLlmCaller(client).CompleteJsonAsync<Sample>(Request, NoProblems);

        Assert.Equal(new[] { 1, 2 }, result.Numbers);
        Assert.Equal("Hola", result.AnswerText);
        var request = Assert.Single(client.Requests);
        Assert.True(request.ExpectJson);
    }

    [Fact]
    public async Task ReplyWrappedInCodeFence_IsStillParsed()
    {
        var client = new FakeLlmClient().Reply("Claro:\n```json\n{\"found\": false, \"answer_text\": \"\"}\n```");

        var result = await new StructuredLlmCaller(client).CompleteJsonAsync<Sample>(Request, NoProblems);

        Assert.False(result.Found);
    }

    [Fact]
    public async Task BrokenJson_IsRetriedOnceWithTheProblem()
    {
        var client = new FakeLlmClient()
            .Reply("""{"found": true, "answer_text": "sin cerrar" """)
            .Reply("""{"found": true, "answer_text": "ok"}""");

        var result = await new StructuredLlmCaller(client).CompleteJsonAsync<Sample>(Request, NoProblems);

        Assert.Equal("ok", result.AnswerText);
        Assert.Equal(2, client.Requests.Count);
        var correction = client.Requests[1].PreviousAttempt;
        Assert.NotNull(correction);
        Assert.Contains("sin cerrar", correction.InvalidReply);
        Assert.Contains("not valid JSON", correction.Problem);
    }

    [Fact]
    public async Task FailedValidation_IsRetriedWithTheValidationProblem()
    {
        var client = new FakeLlmClient()
            .Reply("""{"found": true, "answer_text": ""}""")
            .Reply("""{"found": true, "answer_text": "ahora sí"}""");

        var result = await new StructuredLlmCaller(client).CompleteJsonAsync<Sample>(Request, RequireAnswer);

        Assert.Equal("ahora sí", result.AnswerText);
        Assert.Equal("answer_text must not be empty.", client.Requests[1].PreviousAttempt!.Problem);
    }

    [Fact]
    public async Task TwoInvalidReplies_ThrowInvalidResponse()
    {
        var client = new FakeLlmClient().Reply("no es json").Reply("tampoco");

        var exception = await Assert.ThrowsAsync<LlmException>(
            () => new StructuredLlmCaller(client).CompleteJsonAsync<Sample>(Request, NoProblems));

        Assert.Equal(LlmErrorKind.InvalidResponse, exception.Kind);
        Assert.Equal(2, client.Requests.Count);
    }

    [Fact]
    public async Task GatewayErrors_AreNotRetriedHere()
    {
        // LiteLLM already retries and falls back between providers; retrying again would waste quota.
        var client = new FakeLlmClient().Throw(LlmErrorKind.RateLimited);

        var exception = await Assert.ThrowsAsync<LlmException>(
            () => new StructuredLlmCaller(client).CompleteJsonAsync<Sample>(Request, NoProblems));

        Assert.Equal(LlmErrorKind.RateLimited, exception.Kind);
        Assert.Single(client.Requests);
    }

    private static IReadOnlyList<string> NoProblems(Sample sample) => [];

    private static IReadOnlyList<string> RequireAnswer(Sample sample) =>
        string.IsNullOrWhiteSpace(sample.AnswerText) ? ["answer_text must not be empty."] : [];

    private sealed record Sample(bool Found, string? AnswerText, int[]? Numbers);
}
