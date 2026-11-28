using Mnemo.Application.Retrieval;

namespace Mnemo.Tests.Retrieval;

public class SpanishQueryBuilderTests
{
    [Fact]
    public void Build_DropsStopwordsAndPunctuation()
    {
        Assert.Equal("\"sesgo\"*", SpanishQueryBuilder.Build("¿Qué es el sesgo?"));
    }

    [Fact]
    public void Build_RemovesAccentsAndLowercases()
    {
        Assert.Equal("\"regresion\"* OR \"logistica\"*", SpanishQueryBuilder.Build("Regresión LOGÍSTICA"));
    }

    [Theory]
    [InlineData("árboles", "\"arbol\"*")]
    [InlineData("redes", "\"red\"*")]
    [InlineData("clases", "\"clas\"*")]     // imperfect stem, but the prefix still matches "clase" and "clases"
    [InlineData("ia", "\"ia\"")]
    [InlineData("funciones", "\"funcion\"*")]
    [InlineData("datos", "\"dato\"*")]
    [InlineData("varianza", "\"varianza\"*")]
    public void Build_StripsPluralsAndUsesPrefixes(string word, string expected)
    {
        Assert.Equal(expected, SpanishQueryBuilder.Build(word));
    }

    [Fact]
    public void Build_JoinsTermsWithOrAndRemovesDuplicates()
    {
        Assert.Equal("\"sesgo\"* OR \"varianza\"*", SpanishQueryBuilder.Build("sesgo, varianza y sesgo"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("¿qué es eso?")]
    [InlineData("¿¿??!!")]
    public void Build_ReturnsNullWithoutSearchableTerms(string question)
    {
        Assert.Null(SpanishQueryBuilder.Build(question));
    }

    [Fact]
    public void Build_NeverLetsFtsSyntaxThrough()
    {
        var query = SpanishQueryBuilder.Build("\"sesgo*\" AND (varianza) NOT NEAR -bias ^col: {xy}");

        Assert.Equal("\"sesgo\"* OR \"and\"* OR \"varianza\"* OR \"not\"* OR \"near\"* OR \"bia\"* OR \"col\"* OR \"xy\"", query);
        // Every term is a quoted run of letters/digits, optionally followed by the prefix star.
        Assert.All(query!.Split(" OR "), term => Assert.Matches("^\"[a-z0-9]+\"\\*?$", term));
    }

    [Fact]
    public void Build_LimitsTheNumberOfTerms()
    {
        var question = string.Join(" ", Enumerable.Range(1, 30).Select(i => $"palabra{i}"));

        var query = SpanishQueryBuilder.Build(question);

        Assert.Equal(SpanishQueryBuilder.MaxTerms, query!.Split(" OR ").Length);
    }
}
