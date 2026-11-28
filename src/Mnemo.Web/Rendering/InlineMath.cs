using System.Text;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using System.Text.Unicode;
using Microsoft.AspNetCore.Components;

namespace Mnemo.Web.Rendering;

/// <summary>
/// Marks up `$...$` in plain text (headings, citation labels) the same way Markdig does in note bodies,
/// so KaTeX draws it in the browser. Everything else is HTML-encoded.
/// </summary>
public static partial class InlineMath
{
    // Keeps accents and "›" readable in the HTML; only markup characters are escaped.
    private static readonly HtmlEncoder Encoder = HtmlEncoder.Create(UnicodeRanges.All);

    [GeneratedRegex(@"\$([^$]+)\$")]
    private static partial Regex Dollar();

    public static MarkupString ToHtml(string text)
    {
        var html = new StringBuilder();
        var position = 0;
        foreach (Match match in Dollar().Matches(text))
        {
            html.Append(Encoder.Encode(text[position..match.Index]));
            html.Append("<span class=\"math\">\\(")
                .Append(Encoder.Encode(match.Groups[1].Value))
                .Append("\\)</span>");
            position = match.Index + match.Length;
        }

        html.Append(Encoder.Encode(text[position..]));
        return new MarkupString(html.ToString());
    }
}
