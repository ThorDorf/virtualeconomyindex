#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Search;
#pragma warning restore IDE0130

/// <summary>The section <c>SearchQuery</c>.</summary>
public sealed class SearchQueryOptions
{
    public const string SectionName = "SearchQuery";

    /// <summary>
    /// What players call things, by the slugs of the games it belongs to ("osrs rs3"): "tbow" is "Twisted bow". A nickname has one
    /// word or more, and may be a part of what is typed ("bfk fade").
    /// </summary>
    public Dictionary<string, Dictionary<string, string>> Nicknames { get; } = new(StringComparer.Ordinal);

    public SearchWeightOptions Weights { get; } = new();
}
