using System.Text;

namespace Mnemo.Application.Llm;

/// <summary>
/// Models often write LaTeX inside JSON strings with single backslashes ("\frac", "\text", "\(").
/// Some of those are invalid JSON escapes (the parse fails), and worse, some are valid ones with another
/// meaning: "\text" would become a TAB followed by "ext", "\bar" a backspace followed by "ar".
/// This doubles the backslash of every LaTeX command inside a string before the JSON is parsed,
/// and leaves real JSON escapes (\n, \", \\, é, ...) alone.
/// </summary>
public static class LatexJsonRepair
{
    /// <summary>
    /// LaTeX commands that start with a letter JSON also uses as an escape (b, f, n, r, t, u).
    /// Only these exact words are treated as LaTeX; anything else after \n, \t... stays a JSON escape,
    /// so "\nHola" is still a new line followed by "Hola".
    /// </summary>
    private static readonly HashSet<string> AmbiguousCommands =
    [
        "bar", "beta", "begin", "big", "bigg", "binom", "bmod", "boldsymbol", "bot", "bullet", "breve",
        "frac", "forall", "flat", "frown",
        "nabla", "ne", "neq", "neg", "nu", "not", "ni", "notin", "nolimits", "nmid", "newline", "nleq", "ngeq",
        "rho", "right", "rightarrow", "Rightarrow", "rangle", "rceil", "rfloor", "rm", "rbrace",
        "tau", "tan", "tanh", "text", "textbf", "textit", "textrm", "texttt", "theta", "tilde", "times", "to", "top",
        "triangle", "tfrac",
        "underline", "underbrace", "uparrow", "upsilon",
    ];

    public static string Repair(string json)
    {
        var output = new StringBuilder(json.Length + 16);
        var insideString = false;
        for (var index = 0; index < json.Length; index++)
        {
            var current = json[index];
            if (!insideString)
            {
                insideString = current == '"';
                output.Append(current);
                continue;
            }

            if (current == '"')
            {
                insideString = false;
                output.Append(current);
                continue;
            }

            if (current != '\\' || index + 1 >= json.Length)
            {
                output.Append(current);
                continue;
            }

            var next = json[index + 1];
            if (IsLatexCommand(json, index + 1))
            {
                // Make the backslash literal: "\frac" -> "\\frac".
                output.Append('\\').Append('\\');
                continue;
            }

            if (IsValidJsonEscape(json, index + 1))
            {
                output.Append(current).Append(next);
                index++;
                continue;
            }

            // Any other escape is invalid JSON (e.g. "\(" or "\,"): keep it as a literal backslash.
            output.Append('\\').Append('\\');
        }

        return output.ToString();
    }

    private static bool IsLatexCommand(string json, int start)
    {
        if (!char.IsAsciiLetter(json[start]))
        {
            return false;
        }

        var end = start;
        while (end < json.Length && char.IsAsciiLetter(json[end]))
        {
            end++;
        }

        var word = json[start..end];
        return "bfnrtu".Contains(word[0]) ? AmbiguousCommands.Contains(word) : true;
    }

    private static bool IsValidJsonEscape(string json, int start) => json[start] switch
    {
        '"' or '\\' or '/' or 'b' or 'f' or 'n' or 'r' or 't' => true,
        'u' => start + 4 < json.Length && json.Substring(start + 1, 4).All(char.IsAsciiHexDigit),
        _ => false,
    };
}
