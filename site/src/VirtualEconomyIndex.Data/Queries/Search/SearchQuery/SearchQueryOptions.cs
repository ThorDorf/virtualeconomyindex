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

    /// <summary>The slugs of the items everybody knows, by the slug of the game, best known first: "charizard" is the one of the Base Set. They come before equally good titles.</summary>
    public Dictionary<string, List<string>> WellKnownItems { get; } = new(StringComparer.Ordinal);

    /// <summary>The slugs of the item categories that come after equally good titles, by the slug of the game: a card before the boxes with its name.</summary>
    public Dictionary<string, List<string>> CategoriesShownLast { get; } = new(StringComparer.Ordinal);

    public SearchWeightOptions Weights { get; } = new();
}
