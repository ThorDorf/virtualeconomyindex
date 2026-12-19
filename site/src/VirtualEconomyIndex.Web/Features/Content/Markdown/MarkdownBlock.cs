namespace VirtualEconomyIndex.Web.Features.Content.Markdown;

/// <summary>One top-level block of a Markdown body, rendered as safe HTML.</summary>
public sealed record MarkdownBlock(string Html, MarkdownBlockKind Kind);
