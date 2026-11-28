using Mnemo.Domain.Notes;

namespace Mnemo.Tests.Domain;

public class NotionNameTests
{
    [Theory]
    [InlineData("Mi resumen 1a2b3c4d5e6f7a8b9c0d1e2f3a4b5c6d.md", "Mi resumen")]
    [InlineData("Mi resumen 1A2B3C4D5E6F7A8B9C0D1E2F3A4B5C6D.md", "Mi resumen")]
    [InlineData("06-sesgo-varianza.md", "06-sesgo-varianza")]
    [InlineData("Teoría de la Computación  0123456789abcdef0123456789abcdef.md", "Teoría de la Computación")]
    public void CleanFileName_RemovesExtensionAndNotionId(string fileName, string expected)
    {
        Assert.Equal(expected, NotionName.CleanFileName(fileName));
    }

    [Theory]
    [InlineData("Theory of Computation 0123456789abcdef0123456789abcdef", "Theory of Computation")]
    [InlineData("Machine Learning", "Machine Learning")]
    [InlineData("  Machine Learning  ", "Machine Learning")]
    public void Clean_RemovesNotionIdFromFolderNames(string folderName, string expected)
    {
        Assert.Equal(expected, NotionName.Clean(folderName));
    }

    [Theory]
    [InlineData("Resumen 1a2b3c")]                                  // too short to be an id
    [InlineData("Resumen 1a2b3c4d5e6f7a8b9c0d1e2f3a4b5c6dz")]       // not hex
    [InlineData("Resumen1a2b3c4d5e6f7a8b9c0d1e2f3a4b5c6d")]         // no space before it
    public void Clean_KeepsNamesThatDoNotEndInANotionId(string name)
    {
        Assert.Equal(name, NotionName.Clean(name));
    }

    [Fact]
    public void Clean_KeepsANameMadeOnlyOfAnId()
    {
        Assert.Equal("1a2b3c4d5e6f7a8b9c0d1e2f3a4b5c6d", NotionName.Clean("1a2b3c4d5e6f7a8b9c0d1e2f3a4b5c6d"));
    }
}
