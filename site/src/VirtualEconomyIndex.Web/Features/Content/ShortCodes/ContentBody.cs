using VirtualEconomyIndex.Web.Features.Content.Markdown;

namespace VirtualEconomyIndex.Web.Features.Content.ShortCodes;

/// <summary>
/// A Markdown body ready for a view: its segments, its level 2 headings, its word count and the text of every code
/// that could not be resolved.
/// </summary>
public sealed record ContentBody(
    IReadOnlyList<ContentSegment> Segments,
    IReadOnlyList<ContentHeading> Headings,
    int WordCount,
    IReadOnlyList<string> UnresolvedCodes)
{
    /// <summary>The game the text is about, whose currency its prices are in; null for a text about no single game.</summary>
    public string? GameSlug { get; init; }
}
