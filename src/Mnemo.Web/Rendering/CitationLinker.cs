using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;

namespace Mnemo.Web.Rendering;

/// <summary>Turns the [n] markers of a rendered answer into links to the cited chunk.</summary>
public static partial class CitationLinker
{
    [GeneratedRegex(@"\[(\d+)\]")]
    private static partial Regex Marker();

    /// <param name="hrefByNumber">Link target for each citation number; markers without one are left as text.</param>
    public static MarkupString Link(MarkupString html, IReadOnlyDictionary<int, string> hrefByNumber)
    {
        var linked = Marker().Replace(html.Value, match =>
            int.TryParse(match.Groups[1].Value, out var number) && hrefByNumber.TryGetValue(number, out var href)
                ? $"<a class=\"cite\" href=\"{href}\" title=\"Ver fuente {number}\">{number}</a>"
                : match.Value);
        return new MarkupString(linked);
    }
}
