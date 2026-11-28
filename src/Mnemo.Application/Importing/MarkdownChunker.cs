using System.Text;
using System.Text.RegularExpressions;
using Mnemo.Domain.Notes;

namespace Mnemo.Application.Importing;

/// <summary>
/// Splits a Markdown note into one chunk per section (under a #, ## or ### heading).
/// <list type="bullet">
/// <item>The first # heading, when it comes before any other heading, is the note title and is not part of the paths.</item>
/// <item>Lines inside fenced code blocks are never headings (Python comments start with "# ").</item>
/// <item>Text before the first section goes into a chunk with an empty heading path.</item>
/// <item>Sections longer than <see cref="MaxChunkLength"/> are split between paragraphs,
/// never inside a code block, a table or a $$ math block.</item>
/// </list>
/// </summary>
public sealed partial class MarkdownChunker
{
    public const int MaxChunkLength = 3000;
    private const int MaxHeadingLevel = 3;

    [GeneratedRegex(@"^(#{1,3})[ \t]+(.+?)[ \t]*#*[ \t]*$")]
    private static partial Regex HeadingLine();

    public ChunkedNote Split(string markdown, string fallbackTitle)
    {
        ArgumentNullException.ThrowIfNull(markdown);
        ArgumentException.ThrowIfNullOrWhiteSpace(fallbackTitle);

        var sections = ReadSections(Normalize(markdown), out var title);
        var chunks = new List<Chunk>();
        foreach (var section in sections)
        {
            foreach (var part in SplitLongText(section.Text))
            {
                chunks.Add(new Chunk(chunks.Count, section.HeadingPath, part));
            }
        }

        return new ChunkedNote(title ?? fallbackTitle.Trim(), chunks);
    }

    private static string Normalize(string markdown) =>
        NotionMarkup.Clean(markdown.TrimStart('﻿').Replace("\r\n", "\n").Replace('\r', '\n'));

    private static List<Section> ReadSections(string markdown, out string? title)
    {
        title = null;
        var sections = new List<Section>();
        var headings = new string?[MaxHeadingLevel + 1]; // index = heading level, 0 unused
        var currentPath = HeadingPath.Empty;
        var body = new StringBuilder();
        var fence = new FenceTracker();
        var sawAnyHeading = false;

        foreach (var line in markdown.Split('\n'))
        {
            var heading = fence.IsInsideFence ? null : ParseHeading(line);
            fence.Observe(line);

            if (heading is null)
            {
                body.Append(line).Append('\n');
                continue;
            }

            AddSection(sections, currentPath, body);
            body.Clear();

            var (level, text) = heading.Value;
            if (!sawAnyHeading && level == 1)
            {
                title = text;
            }
            else
            {
                headings[level] = text;
                Array.Clear(headings, level + 1, MaxHeadingLevel - level);
                currentPath = new HeadingPath(headings.Where(segment => segment is not null)!);
            }

            sawAnyHeading = true;
        }

        AddSection(sections, currentPath, body);
        return sections;
    }

    private static (int Level, string Text)? ParseHeading(string line)
    {
        var match = HeadingLine().Match(line);
        return match.Success ? (match.Groups[1].Length, match.Groups[2].Value.Trim()) : null;
    }

    private static void AddSection(List<Section> sections, HeadingPath path, StringBuilder body)
    {
        var text = body.ToString().Trim('\n', ' ', '\t');
        if (text.Length > 0)
        {
            sections.Add(new Section(path, text));
        }
    }

    private static IEnumerable<string> SplitLongText(string text)
    {
        if (text.Length <= MaxChunkLength)
        {
            yield return text;
            yield break;
        }

        var current = new StringBuilder();
        foreach (var block in ReadBlocks(text))
        {
            var separatorLength = current.Length > 0 ? 2 : 0;
            if (current.Length > 0 && current.Length + separatorLength + block.Length > MaxChunkLength)
            {
                yield return current.ToString();
                current.Clear();
            }

            if (current.Length > 0)
            {
                current.Append("\n\n");
            }

            // A single block longer than the limit (e.g. a big code block) stays whole.
            current.Append(block);
        }

        if (current.Length > 0)
        {
            yield return current.ToString();
        }
    }

    /// <summary>Paragraph-level blocks; blank lines inside code or $$ blocks don't end a block.</summary>
    private static IEnumerable<string> ReadBlocks(string text)
    {
        var block = new StringBuilder();
        var fence = new FenceTracker();
        var insideMath = false;

        foreach (var line in text.Split('\n'))
        {
            var isBlank = line.Trim().Length == 0;
            if (isBlank && !fence.IsInsideFence && !insideMath)
            {
                if (block.Length > 0)
                {
                    yield return block.ToString().TrimEnd('\n');
                    block.Clear();
                }

                continue;
            }

            if (!fence.IsInsideFence && line.Trim() == "$$")
            {
                insideMath = !insideMath;
            }

            fence.Observe(line);
            block.Append(line).Append('\n');
        }

        if (block.Length > 0)
        {
            yield return block.ToString().TrimEnd('\n');
        }
    }

    private sealed record Section(HeadingPath HeadingPath, string Text);

    /// <summary>Tracks whether we are inside a ``` or ~~~ fenced code block.</summary>
    private sealed class FenceTracker
    {
        private string? _openFence;

        public bool IsInsideFence => _openFence is not null;

        public void Observe(string line)
        {
            var trimmed = line.TrimStart();
            var marker = trimmed.StartsWith("```", StringComparison.Ordinal) ? "```"
                : trimmed.StartsWith("~~~", StringComparison.Ordinal) ? "~~~"
                : null;
            if (marker is null)
            {
                return;
            }

            if (_openFence is null)
            {
                _openFence = marker;
            }
            else if (_openFence == marker)
            {
                _openFence = null;
            }
        }
    }
}
