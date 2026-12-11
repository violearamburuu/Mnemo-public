using Mnemo.Application.Llm;

namespace Mnemo.Tests.Llm;

/// <summary>Returns canned replies in order and records every request. Never touches the network.</summary>
public sealed class FakeLlmClient : ILlmClient
{
    private readonly Queue<Func<LlmRequest, string>> _replies = new();

    public List<LlmRequest> Requests { get; } = [];

    public FakeLlmClient Reply(string reply)
    {
        _replies.Enqueue(_ => reply);
        return this;
    }

    public FakeLlmClient Reply(Func<LlmRequest, string> reply)
    {
        _replies.Enqueue(reply);
        return this;
    }

    public FakeLlmClient Throw(LlmErrorKind kind, TimeSpan? retryAfter = null)
    {
        _replies.Enqueue(_ => throw new LlmException(kind, $"fake {kind}", retryAfter: retryAfter));
        return this;
    }

    public Task<string> CompleteAsync(LlmRequest request, CancellationToken cancellationToken = default)
    {
        Requests.Add(request);
        if (_replies.Count == 0)
        {
            throw new InvalidOperationException("FakeLlmClient got an unexpected call.");
        }

        return Task.FromResult(_replies.Dequeue()(request));
    }
}
