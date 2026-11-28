using Markdig;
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

    public MarkupString Render(string markdown) =>
        new(Markdown.ToHtml(markdown ?? string.Empty, _pipeline));
}
