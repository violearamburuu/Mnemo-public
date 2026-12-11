namespace Mnemo.Infrastructure.Llm;

internal static class LlmHttpClient
{
    public const string Name = "llm";

    public static HttpClient Create(IHttpClientFactory httpClients, LlmProviderOptions provider)
    {
        var client = httpClients.CreateClient(Name);
        // A trailing slash makes relative paths like "chat/completions" append instead of replace.
        client.BaseAddress = new Uri(provider.BaseUrl.TrimEnd('/') + "/");
        client.Timeout = TimeSpan.FromSeconds(provider.TimeoutSeconds);
        return client;
    }
}
