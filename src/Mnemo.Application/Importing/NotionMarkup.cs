using System.Text;
using System.Text.RegularExpressions;

namespace Mnemo.Application.Importing;

/// <summary>
/// Notion's Markdown export leaves some HTML in the text. Mnemo never renders raw HTML (it would show up as
/// literal tags) and the model doesn't need it, so the import turns it into plain Markdown:
/// <list type="bullet">
/// <item>&lt;aside&gt; callouts become "&gt;" quotes; the Notion icon &lt;img&gt; inside them is dropped.</item>
/// <item>&lt;u&gt;underline&lt;/u&gt; keeps only its text.</item>
/// <item>&lt;br&gt; becomes " · " inside table rows (a table cell can't hold a line break) and a new line elsewhere.</item>
/// </list>
/// Fenced code blocks are left exactly as they are: "&lt;T&gt;" there is code, not HTML.
/// </summary>
public static partial class NotionMarkup
{
    [GeneratedRegex(@"^\s*<img\s[^>]*>\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex ImageTagLine();

    [GeneratedRegex(@"</?u>", RegexOptions.IgnoreCase)]
    private static partial Regex UnderlineTag();

    [GeneratedRegex(@"<br\s*/?>", RegexOptions.IgnoreCase)]
    private static partial Regex LineBreakTag();

    /// <param name="markdown">Text with "\n" line endings.</param>
    public static string Clean(string markdown)
    {
        var output = new StringBuilder(markdown.Length);
        var insideCode = false;
        var insideCallout = false;
        foreach (var line in markdown.Split('\n'))
        {
            var trimmed = line.Trim();
            if (trimmed.StartsWith("```", StringComparison.Ordinal))
            {
                insideCode = !insideCode;
                AppendLine(output, line, insideCallout);
                continue;
            }

            if (insideCode)
            {
                AppendLine(output, line, insideCallout);
                continue;
            }

            if (trimmed.Equals("<aside>", StringComparison.OrdinalIgnoreCase))
            {
                insideCallout = true;
                continue;
            }

            if (trimmed.Equals("</aside>", StringComparison.OrdinalIgnoreCase))
            {
                insideCallout = false;
                continue;
            }

            if (ImageTagLine().IsMatch(line))
            {
                continue;
            }

            var cleaned = UnderlineTag().Replace(line, string.Empty);
            cleaned = LineBreakTag().Replace(cleaned, trimmed.StartsWith('|') ? " · " : "\n");
            foreach (var part in cleaned.Split('\n'))
            {
                AppendLine(output, part, insideCallout);
            }
        }

        return output.ToString(0, Math.Max(0, output.Length - 1));
    }

    private static void AppendLine(StringBuilder output, string line, bool insideCallout)
    {
        if (insideCallout)
        {
            output.Append(line.Length == 0 ? ">" : "> " + line);
        }
        else
        {
            output.Append(line);
        }

        output.Append('\n');
    }
}
