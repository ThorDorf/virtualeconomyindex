using System.ComponentModel.DataAnnotations;
using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.TradingCardLists.List;

/// <summary>The lists of cards across all sets of a card game (<c>/{game}/prices/{list}/</c>).</summary>
public sealed class TradingCardListOptions
{
    public const string SectionName = "TradingCardLists";

    /// <summary>The cards of a list. A binder page has nine pockets and two pages stand side by side.</summary>
    [Range(1, 200)]
    public int CardCount { get; set; } = 54;

    /// <summary>A list with fewer cards than this is not found: a nearly empty page helps nobody.</summary>
    [Range(1, 200)]
    public int MinimumCardCount { get; set; } = 9;

    /// <summary>The cards read for every card shown, where <see cref="TradingCardListDefinition.MinimumChangedDays"/> leaves some out.</summary>
    [Range(1, 10)]
    public int ReadFactor { get; set; } = 3;

    /// <summary>The lists of each game by its slug, each under the last part of its address, which is also the prefix of its texts.</summary>
    public Dictionary<string, Dictionary<string, TradingCardListDefinition>> Games { get; } = new(StringComparer.Ordinal);
}

/// <summary>What a list holds. Sealed products are never in one.</summary>
public sealed class TradingCardListDefinition
{
    /// <summary>The place of the list among the links to the others.</summary>
    public int SortOrder { get; set; }

    /// <summary>The order of the cards.</summary>
    public ItemListSort Sort { get; set; }

    /// <summary>The lowest price in United States dollars, or null.</summary>
    public decimal? MinimumPrice { get; set; }

    /// <summary>The highest price in United States dollars, or null.</summary>
    public decimal? MaximumPrice { get; set; }

    /// <summary>Cards that rose by more than this in 30 days are left out, or null for no limit.</summary>
    public decimal? MaximumChangePercent { get; set; }

    /// <summary>The price must have changed on at least this many of the last 30 days, so that one odd sale makes no riser.</summary>
    [Range(0, 29)]
    public int MinimumChangedDays { get; set; }

    /// <summary>Whether only the most valuable card of every set is listed.</summary>
    public bool OnePerSet { get; set; }
}
