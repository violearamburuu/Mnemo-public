using Microsoft.Extensions.DependencyInjection;
using Mnemo.Application.Importing;

namespace Mnemo.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton<MarkdownChunker>();
        return services;
    }
}
