namespace VirtualEconomyIndex.Web.Features.Content.Markdown;

/// <summary>The kind of one top-level Markdown block, so a page can place a component between paragraphs.</summary>
public enum MarkdownBlockKind
{
    Paragraph,
    Heading,
    Other,
}
