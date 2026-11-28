using Markdig;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using Microsoft.AspNetCore.Components;

namespace Mnemo.Web.Rendering;

/// <summary>
/// Turns note and answer Markdown into HTML. Math ($...$, $$...$$) is left in elements with the
/// class "math" for KaTeX to draw in the browser. Raw HTML is disabled: answers come from a model,
/// so nothing it writes may become a script or a tag.
/// </summary>
public sealed class MarkdownRenderer
{
    private readonly MarkdownPipeline _pipeline = new MarkdownPipelineBuilder()
        .UseMathematics()
        .UsePipeTables()
        .UseEmphasisExtras()
        .UseAutoLinks()
        .DisableHtml()
        .Build();

    /// <param name="imageBaseUrl">
    /// Where relative image links point to (e.g. "apuntes/archivo/3/"), so a note's images load from its own folder.
    /// Null leaves image links as they are.
    /// </param>
    public MarkupString Render(string markdown, string? imageBaseUrl = null)
    {
        var document = Markdown.Parse(markdown ?? string.Empty, _pipeline);
        foreach (var image in document.Descendants<LinkInline>().Where(link => link.IsImage))
        {
            if (imageBaseUrl is not null && IsRelative(image.Url))
            {
                image.Url = imageBaseUrl + image.Url;
            }

            image.GetAttributes().AddPropertyIfNotExist("loading", "lazy");
        }

        return new MarkupString(document.ToHtml(_pipeline));
    }

    private static bool IsRelative(string? url) =>
        !string.IsNullOrWhiteSpace(url)
        && !url.StartsWith('/')
        && !url.StartsWith('#')
        && !Uri.TryCreate(url, UriKind.Absolute, out _);
}
