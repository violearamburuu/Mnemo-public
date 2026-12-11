using Microsoft.Extensions.Logging.Abstractions;
using Mnemo.Application.Llm;
using Mnemo.Infrastructure.Llm;

namespace Mnemo.Tests.Llm;

public class FallbackLlmClientTests
{
    private static readonly LlmRequest Request = new(LlmTask.Answer, "s", "u");

    private readonly List<TimeSpan> _waits = [];

    [Fact]
    public async Task Complete_FirstProviderAnswers_DoesNotCallTheOthers()
    {
        var first = new FakeLlmClient().Reply("primero");
        var second = new FakeLlmClient();

        var reply = await CreateClient(first, second).CompleteAsync(Request);

        Assert.Equal("primero", reply);
        Assert.Empty(second.Requests);
    }

    [Theory]
    [InlineData(LlmErrorKind.Unavailable)]
    [InlineData(LlmErrorKind.Timeout)]
    public async Task Complete_ProviderDownOrSlow_MovesToTheNextOneWithoutWaiting(LlmErrorKind kind)
    {
        var first = new FakeLlmClient().Throw(kind);
        var second = new FakeLlmClient().Reply("segundo");

        var reply = await CreateClient(first, second).CompleteAsync(Request);

        Assert.Equal("segundo", reply);
        Assert.Same(Request, second.Requests.Single());
        Assert.Empty(_waits);
    }

    [Fact]
    public async Task Complete_RateLimitedWithShortWait_RetriesTheSameProviderOnce()
    {
        var first = new FakeLlmClient().Throw(LlmErrorKind.RateLimited, TimeSpan.FromSeconds(5)).Reply("después de esperar");
        var second = new FakeLlmClient();

        var reply = await CreateClient(first, second).CompleteAsync(Request);

        Assert.Equal("después de esperar", reply);
        Assert.Equal([TimeSpan.FromSeconds(5)], _waits);
        Assert.Empty(second.Requests);
    }

    [Fact]
    public async Task Complete_RateLimitedWithoutRetryAfter_WaitsTheDefault()
    {
        var first = new FakeLlmClient().Throw(LlmErrorKind.RateLimited).Reply("ok");

        await CreateClient(first).CompleteAsync(Request);

        Assert.Equal([FallbackLlmClient.DefaultRetryWait], _waits);
    }

    [Fact]
    public async Task Complete_RateLimitedWithRetryAfterInThePast_RetriesWithoutWaiting()
    {
        var first = new FakeLlmClient().Throw(LlmErrorKind.RateLimited, TimeSpan.FromSeconds(-3)).Reply("ok");

        var reply = await CreateClient(first).CompleteAsync(Request);

        Assert.Equal("ok", reply);
        Assert.Equal([TimeSpan.Zero], _waits);
    }

    [Fact]
    public async Task Complete_RateLimitedWithLongWait_MovesOnInsteadOfWaiting()
    {
        var first = new FakeLlmClient().Throw(LlmErrorKind.RateLimited, TimeSpan.FromMinutes(1));
        var second = new FakeLlmClient().Reply("segundo");

        var reply = await CreateClient(first, second).CompleteAsync(Request);

        Assert.Equal("segundo", reply);
        Assert.Empty(_waits);
    }

    [Fact]
    public async Task Complete_RateLimitedTwice_MovesToTheNextProvider()
    {
        var first = new FakeLlmClient().Throw(LlmErrorKind.RateLimited).Throw(LlmErrorKind.RateLimited);
        var second = new FakeLlmClient().Reply("segundo");

        var reply = await CreateClient(first, second).CompleteAsync(Request);

        Assert.Equal("segundo", reply);
        Assert.Equal(2, first.Requests.Count);
    }

    [Theory]
    [InlineData(LlmErrorKind.Unauthorized)]
    [InlineData(LlmErrorKind.Forbidden)]
    [InlineData(LlmErrorKind.InvalidResponse)]
    public async Task Complete_SetupOrReplyProblem_FailsWithoutFallingBack(LlmErrorKind kind)
    {
        var first = new FakeLlmClient().Throw(kind);
        var second = new FakeLlmClient();

        var exception = await Assert.ThrowsAsync<LlmException>(() => CreateClient(first, second).CompleteAsync(Request));

        Assert.Equal(kind, exception.Kind);
        Assert.Empty(second.Requests);
    }

    [Fact]
    public async Task Complete_EveryProviderFails_ThrowsTheLastFailure()
    {
        var first = new FakeLlmClient().Throw(LlmErrorKind.Unavailable);
        var second = new FakeLlmClient().Throw(LlmErrorKind.Timeout);

        var exception = await Assert.ThrowsAsync<LlmException>(() => CreateClient(first, second).CompleteAsync(Request));

        Assert.Equal(LlmErrorKind.Timeout, exception.Kind);
    }

    [Fact]
    public async Task Complete_WithoutProviders_IsNotConfigured()
    {
        var exception = await Assert.ThrowsAsync<LlmException>(() => CreateClient().CompleteAsync(Request));

        Assert.Equal(LlmErrorKind.NotConfigured, exception.Kind);
    }

    private FallbackLlmClient CreateClient(params ILlmClient[] providers) =>
        new(providers, NullLogger<FallbackLlmClient>.Instance, (wait, _) =>
        {
            _waits.Add(wait);
            return Task.CompletedTask;
        });
}
