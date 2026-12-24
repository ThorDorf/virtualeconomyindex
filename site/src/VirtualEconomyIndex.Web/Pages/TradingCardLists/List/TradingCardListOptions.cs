using System.ComponentModel.DataAnnotations;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Pages.Movers.List;

namespace VirtualEconomyIndex.Web.Pages.TradingCardLists.List;

/// <summary>The lists of cards across all sets of a card game (<c>/{game}/prices/{list}/</c> and <c>/{game}/movers/gainers/</c>).</summary>
public sealed class TradingCardListOptions
{
    public const string SectionName = "TradingCardLists";

    /// <summary>The cards of a list. A binder page has nine pockets and two pages stand side by side.</summary>
    [Range(1, 200)]
    public int CardCount { get; set; } = 54;

    /// <summary>A list with fewer cards than this is not found: a nearly empty page helps nobody.</summary>
    [Range(1, 200)]
    public int MinimumCardCount { get; set; } = 9;

    /// <summary>The cards read for every card shown, because cards whose price jumped are left out.</summary>
    [Range(1, 10)]
    public int ReadFactor { get; set; } = 3;

    /// <summary>The lists of a game that are named in the bar of its pages.</summary>
    [Range(0, 5)]
    public int NavigationListCount { get; set; } = 2;

    /// <summary>The lists of each game by its slug, each under a name that is the prefix of its texts and the last part of its address.</summary>
    public Dictionary<string, Dictionary<string, TradingCardListDefinition>> Games { get; } = new(StringComparer.Ordinal);

    /// <summary>The slugs of the lists of a game in their order; empty for a game without.</summary>
    public IReadOnlyList<string> SlugsOf(string gameSlug) => Games.TryGetValue(gameSlug, out var lists)
        ? [.. lists.OrderBy(list => list.Value.SortOrder).Select(list => list.Key)]
        : [];

    /// <summary>The slug of the list at the address of the gainers, or null.</summary>
    public string? GainersSlugOf(string gameSlug) => SlugsOf(gameSlug).FirstOrDefault(listSlug => Games[gameSlug][listSlug].IsGainers);

    /// <summary>The address of a list of <see cref="Games"/>.</summary>
    public string PathOf(string gameSlug, string listSlug) =>
        Games[gameSlug][listSlug].IsGainers ? MoversPaths.Gainers(gameSlug) : $"/{gameSlug}/prices/{listSlug}/";
}

/// <summary>What a list holds. Sealed products are never in one.</summary>
public sealed class TradingCardListDefinition
{
    /// <summary>The place of the list among the links to the others.</summary>
    public int SortOrder { get; set; }

    /// <summary>Whether the list has the address of the gainers of every game, <c>/{game}/movers/gainers/</c> (decision URL-1), in place of its own.</summary>
    public bool IsGainers { get; set; }

    /// <summary>The order of the cards.</summary>
    public ItemListSort Sort { get; set; }

    /// <summary>The lowest price in United States dollars, or null.</summary>
    public decimal? MinimumPrice { get; set; }

    /// <summary>The highest price in United States dollars, or null.</summary>
    public decimal? MaximumPrice { get; set; }

    /// <summary>Whether only the most valuable card of every set is listed.</summary>
    public bool OnePerSet { get; set; }
}
