using Mnemo.Domain.Notes;

namespace Mnemo.Tests.Domain;

public class HeadingPathTests
{
    [Fact]
    public void ToString_JoinsSegmentsWithSeparator()
    {
        var path = new HeadingPath(["Regresión Lineal", "Parte 2", "Mínimos cuadrados"]);

        Assert.Equal("Regresión Lineal › Parte 2 › Mínimos cuadrados", path.ToString());
        Assert.Equal("Mínimos cuadrados", path.Last);
    }

    [Fact]
    public void Constructor_TrimsAndDropsBlankSegments()
    {
        var path = new HeadingPath(["  Ensembles ", "", "   ", "Bagging"]);

        Assert.Equal(["Ensembles", "Bagging"], path.Segments);
    }

    [Fact]
    public void Parse_RoundTripsToString()
    {
        var original = new HeadingPath(["Deep Learning", "Perceptrón"]);

        Assert.Equal(original, HeadingPath.Parse(original.ToString()));
    }

    [Fact]
    public void Equality_ComparesSegmentsNotReferences()
    {
        var first = new HeadingPath(["A", "B"]);
        var second = new HeadingPath(["A", "B"]);

        Assert.Equal(first, second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
        Assert.NotEqual(first, new HeadingPath(["A", "C"]));
    }

    [Fact]
    public void Empty_HasNoSegments()
    {
        Assert.True(HeadingPath.Empty.IsEmpty);
        Assert.Equal(string.Empty, HeadingPath.Empty.Last);
        Assert.Equal(string.Empty, HeadingPath.Empty.ToString());
    }
}
