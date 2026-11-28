using System.Globalization;
using System.Text;

namespace Mnemo.Application.Retrieval;

/// <summary>
/// Turns a question in Spanish into an SQLite FTS5 query.
/// <list type="bullet">
/// <item>Keeps only letters and digits, so user input can never inject FTS syntax.</item>
/// <item>Drops accents and Spanish stopwords ("qué es el sesgo" → sesgo).</item>
/// <item>Uses a light plural strip plus prefix matching, because FTS5 has no Spanish stemmer:
/// "árboles" → "arbol"* matches both "árbol" and "árboles". Terms shorter than 3 letters are matched exactly.</item>
/// <item>Joins terms with OR, so a question with a word that isn't in the notes still finds matches;
/// BM25 ranks chunks that contain more of the terms higher.</item>
/// </list>
/// </summary>
public static class SpanishQueryBuilder
{
    public const int MaxTerms = 12;
    private const int MinTermLength = 2;
    private const int MinPrefixLength = 3;
    private const string Vowels = "aeiou";

    private static readonly HashSet<string> Stopwords = new(StringComparer.Ordinal)
    {
        // articles, prepositions, conjunctions, pronouns
        "el", "la", "los", "las", "un", "una", "unos", "unas", "lo", "al", "del", "de", "a", "en", "y", "e",
        "o", "u", "ni", "que", "con", "sin", "por", "para", "sobre", "entre", "hacia", "desde", "hasta",
        "se", "su", "sus", "le", "les", "me", "mi", "mis", "te", "tu", "tus", "nos", "yo", "vos",
        "este", "esta", "estos", "estas", "ese", "esa", "esos", "esas", "eso", "esto", "aquel",
        "como", "cual", "cuales", "cuando", "donde", "quien", "quienes", "cuanto", "cuantos", "porque",
        "pero", "si", "no", "mas", "muy", "tambien", "ya", "otro", "otra", "otros", "otras",
        // verbs and fillers typical of questions
        "es", "son", "era", "fue", "ser", "estan", "hay", "tiene", "tienen", "puede", "pueden",
        "hace", "sirve", "significa", "explica", "explicame", "explicar", "decime", "dime", "dame",
        "define", "definir", "describe", "describi", "contame", "quiero", "saber",
    };

    /// <returns>The FTS5 MATCH expression, or <c>null</c> when the question has no searchable terms.</returns>
    public static string? Build(string question)
    {
        ArgumentNullException.ThrowIfNull(question);

        var terms = Tokenize(RemoveDiacritics(question.ToLowerInvariant()))
            .Where(token => token.Length >= MinTermLength && !Stopwords.Contains(token))
            .Select(ToSearchTerm)
            .Distinct(StringComparer.Ordinal)
            .Take(MaxTerms)
            .ToList();

        return terms.Count == 0 ? null : string.Join(" OR ", terms);
    }

    private static string ToSearchTerm(string token)
    {
        var stem = StripPlural(token);
        // Quoting keeps a term like "and" or "near" from being read as an FTS operator.
        return stem.Length >= MinPrefixLength ? $"\"{stem}\"*" : $"\"{token}\"";
    }

    /// <summary>
    /// Spanish plurals: consonant + "es" (red-es, árbol-es, función-es) or vowel + "s" (dato-s, clase-s).
    /// </summary>
    private static string StripPlural(string token)
    {
        if (token.Length >= 5 && token.EndsWith("es", StringComparison.Ordinal) && !Vowels.Contains(token[^3]))
        {
            return token[..^2];
        }

        if (token.Length >= 4 && token.EndsWith('s'))
        {
            return token[..^1];
        }

        return token;
    }

    private static IEnumerable<string> Tokenize(string text)
    {
        var token = new StringBuilder();
        foreach (var character in text)
        {
            if (char.IsLetterOrDigit(character))
            {
                token.Append(character);
            }
            else if (token.Length > 0)
            {
                yield return token.ToString();
                token.Clear();
            }
        }

        if (token.Length > 0)
        {
            yield return token.ToString();
        }
    }

    private static string RemoveDiacritics(string text)
    {
        var decomposed = text.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(character);
            }
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }
}
