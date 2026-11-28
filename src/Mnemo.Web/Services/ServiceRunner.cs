namespace Mnemo.Web.Services;

/// <summary>
/// Runs one operation in its own DI scope (and so its own DbContext).
/// A Blazor Server circuit lives for the whole visit; sharing one DbContext across every click would
/// keep stale entities and break when two operations overlap.
/// </summary>
public sealed class ServiceRunner(IServiceScopeFactory scopeFactory)
{
    public async Task<TResult> RunAsync<TService, TResult>(Func<TService, Task<TResult>> operation)
        where TService : notnull
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        return await operation(scope.ServiceProvider.GetRequiredService<TService>());
    }
}
