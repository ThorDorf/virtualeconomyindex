namespace VirtualEconomyIndex.Web.Features.Content.Markdown;

/// <summary>Turns a Markdown body into safe HTML, one top-level block at a time.</summary>
public interface IMarkdownRenderer
{
    MarkdownRendering Render(string markdown);
}
