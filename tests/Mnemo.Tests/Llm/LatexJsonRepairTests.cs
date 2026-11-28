using System.Text.Json;
using Mnemo.Application.Llm;

namespace Mnemo.Tests.Llm;

public class LatexJsonRepairTests
{
    [Theory]
    [InlineData(@"{""a"": ""$\text{reg}(x)$""}", @"$\text{reg}(x)$")]          // \t would be a TAB
    [InlineData(@"{""a"": ""$\bar h(x)$""}", @"$\bar h(x)$")]                  // \b would be a backspace
    [InlineData(@"{""a"": ""$\frac{1}{n}$""}", @"$\frac{1}{n}$")]              // \f would be a form feed
    [InlineData(@"{""a"": ""$\nabla f$ y $\neq$""}", @"$\nabla f$ y $\neq$")] // \n would be a new line
    [InlineData(@"{""a"": ""$\rho$""}", @"$\rho$")]                            // \r would be a carriage return
    [InlineData(@"{""a"": ""$\underline{x}$""}", @"$\underline{x}$")]          // \u would need 4 hex digits
    [InlineData(@"{""a"": ""$y = f(x) + \epsilon$""}", @"$y = f(x) + \epsilon$")] // invalid JSON escape
    [InlineData(@"{""a"": ""\(x\) y \[x\] y $a\,b$""}", @"\(x\) y \[x\] y $a\,b$")] // invalid escapes, not letters
    public void Repair_KeepsLatexBackslashes(string json, string expected)
    {
        Assert.Equal(expected, Parse(json));
    }

    [Theory]
    [InlineData(@"{""a"": ""línea 1\nlínea 2""}", "línea 1\nlínea 2")]
    [InlineData(@"{""a"": ""\nHola""}", "\nHola")]
    [InlineData(@"{""a"": ""dijo \""hola\"" \\ fin""}", "dijo \"hola\" \\ fin")]
    [InlineData(@"{""a"": ""café""}", "café")]
    [InlineData(@"{""a"": ""tab\tsep""}", "tab\tsep")]
    public void Repair_LeavesRealJsonEscapesAlone(string json, string expected)
    {
        Assert.Equal(expected, Parse(json));
    }

    [Fact]
    public void Repair_LeavesAlreadyEscapedLatexAlone()
    {
        Assert.Equal(@"$\frac{a}{b}$ y $\text{x}$", Parse(@"{""a"": ""$\\frac{a}{b}$ y $\\text{x}$""}"));
    }

    [Fact]
    public void Repair_DoesNotTouchBackslashesOutsideStrings()
    {
        const string json = "{\"a\": 1, \"b\": [true, null]}";

        Assert.Equal(json, LatexJsonRepair.Repair(json));
    }

    private static string Parse(string json) =>
        JsonDocument.Parse(LatexJsonRepair.Repair(json)).RootElement.GetProperty("a").GetString()!;
}
