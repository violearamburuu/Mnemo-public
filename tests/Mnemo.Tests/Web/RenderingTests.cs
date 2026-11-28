using Microsoft.AspNetCore.Components;
using Mnemo.Web.Rendering;

namespace Mnemo.Tests.Web;

public class RenderingTests
{
    private readonly MarkdownRenderer _renderer = new();

    [Fact]
    public void Render_LeavesMathForKatex()
    {
        var html = _renderer.Render("La pérdida $L(\\hat{y}, y)$ y\n\n$$\nh(x) = w^T x\n$$").Value;

        Assert.Contains("<span class=\"math\">\\(L(\\hat{y}, y)\\)</span>", html);
        Assert.Contains("<div class=\"math\">", html);
        Assert.Contains("h(x) = w^T x", html);
    }

    [Fact]
    public void Render_DrawsPipeTables()
    {
        var html = _renderer.Render("| Símbolo | Qué es |\n| --- | --- |\n| $T$ | El conjunto |").Value;

        Assert.Contains("<table>", html);
        Assert.Contains("<th>Símbolo</th>", html);
    }

    [Theory]
    [InlineData("<script>alert('x')</script>")]
    [InlineData("<img src=x onerror=alert(1)>")]
    public void Render_NeverOutputsRawHtml(string markdown)
    {
        var html = _renderer.Render(markdown).Value;

        Assert.DoesNotContain("<script", html);
        Assert.DoesNotContain("<img", html);
        Assert.Contains("&lt;", html);
    }

    [Fact]
    public void Link_TurnsKnownMarkersIntoLinks()
    {
        var html = new MarkupString("<p>El sesgo [1] y la varianza [2] y otra [9].</p>");

        var linked = CitationLinker.Link(html, new Dictionary<int, string>
        {
            [1] = "apuntes/nota/3#chunk-10",
            [2] = "apuntes/nota/3#chunk-11",
        }).Value;

        Assert.Contains("<a class=\"cite\" href=\"apuntes/nota/3#chunk-10\" title=\"Ver fuente 1\">1</a>", linked);
        Assert.Contains("href=\"apuntes/nota/3#chunk-11\"", linked);
        Assert.Contains("[9]", linked);
    }
}
