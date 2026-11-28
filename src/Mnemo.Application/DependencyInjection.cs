using Microsoft.Extensions.DependencyInjection;
using Mnemo.Application.Importing;
using Mnemo.Application.Llm;

namespace Mnemo.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton<MarkdownChunker>();
        services.AddScoped<StructuredLlmCaller>();
        return services;
    }
}
