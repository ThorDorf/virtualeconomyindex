namespace VirtualEconomyIndex.Web.Features.Content.Markdown;

/// <summary>The result of rendering a Markdown body: the blocks, the level 2 headings and the word count.</summary>
public sealed record MarkdownRendering(IReadOnlyList<MarkdownBlock> Blocks, IReadOnlyList<ContentHeading> Headings, int WordCount);
