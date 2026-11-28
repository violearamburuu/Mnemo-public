using Microsoft.Extensions.DependencyInjection;
using Mnemo.Application.Asking;
using Mnemo.Application.Cards;
using Mnemo.Application.Exams;
using Mnemo.Application.Importing;
using Mnemo.Application.Llm;

namespace Mnemo.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton<MarkdownChunker>();
        services.AddScoped<StructuredLlmCaller>();
        services.AddScoped<AskService>();
        services.AddSingleton(Random.Shared);
        services.AddSingleton<ExamChunkSampler>();
        services.AddScoped<ExamGenerator>();
        services.AddScoped<ExamGrader>();
        services.AddScoped<CardGenerator>();
        services.AddScoped<CardStudyService>();
        return services;
    }
}
