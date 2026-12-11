using Microsoft.Extensions.DependencyInjection;
using Mnemo.Application.Asking;
using Mnemo.Application.Cards;
using Mnemo.Application.Exams;
using Mnemo.Application.Importing;
using Mnemo.Application.Llm;
using Mnemo.Application.Retrieval;

namespace Mnemo.Tests.Web;

/// <summary>Catches missing DI registrations before they show up as a broken page.</summary>
public class ServiceRegistrationTests(MnemoWebApplicationFactory factory) : IClassFixture<MnemoWebApplicationFactory>
{
    [Theory]
    [InlineData(typeof(INotesImporter))]
    [InlineData(typeof(IChunkRetriever))]
    [InlineData(typeof(IChunkCatalog))]
    [InlineData(typeof(ILlmClient))]
    [InlineData(typeof(AskService))]
    [InlineData(typeof(ExamGenerator))]
    [InlineData(typeof(ExamGrader))]
    [InlineData(typeof(CardGenerator))]
    [InlineData(typeof(CardStudyService))]
    public void Service_CanBeResolved(Type serviceType)
    {
        using var scope = factory.Services.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService(serviceType));
    }
}
