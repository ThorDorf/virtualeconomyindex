using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>The <c>ItemPriceLists</c> configuration section: the price lists of each game and how changes and trades are measured.</summary>
public sealed class ItemPriceListOptions
{
    public const string SectionName = "ItemPriceLists";

    /// <summary>The most rows of a list.</summary>
    [Range(1, 200)]
    public int MaximumItems { get; set; }

    /// <summary>The lists of a game that are named in the bar of its pages.</summary>
    [Range(0, 5)]
    public int NavigationListCount { get; set; }

    /// <summary>The rows of the exchange board on the page of the game; the list itself has them all.</summary>
    [Range(1, 50)]
    public int BoardExcerptItems { get; set; }

    /// <summary>The number of lines in the chart, one per colour of the design system.</summary>
    [Range(1, 6)]
    public int ChartItemCount { get; set; }

    /// <summary>The days the trades are averaged over.</summary>
    [Range(1, 365)]
    public int VolumeWindowDays { get; set; }

    /// <summary>The days of the window an item needs trades on before its trades count.</summary>
    [Range(1, 365)]
    public int MinimumTradedDays { get; set; }

    /// <summary>The share of the named items that need a price. Below it a list ranks and compares nothing: the best item may be one of those still missing.</summary>
    [Range(0, 100)]
    public int MinimumPricedItemsPercent { get; set; }

    /// <summary>How many days a close may be away from the day it stands for.</summary>
    [Range(0, 14)]
    public int ChangeToleranceDays { get; set; }

    /// <summary>A training item leads its method only when the units for the highest level change hands within this many days.</summary>
    [Range(1, 3650)]
    public int MaximumDaysToBuyMethodItems { get; set; }

    /// <summary>The most recipes drawn as bars; the table has them all.</summary>
    [Range(2, 20)]
    public int MaximumRecipeBars { get; set; }

    /// <summary>The first this many rows of a long table of methods are open, the others folded.</summary>
    [Range(2, 100)]
    public int OpenMethodRows { get; set; }

    /// <summary>The days the prices of a recipe are averaged over.</summary>
    [Range(1, 31)]
    public int RecipeAverageDays { get; set; }

    /// <summary>The highest level a recipe may need to open the page: a page about level 99 should not start at level 90.</summary>
    [Range(1, 99)]
    public int MaximumLeadLevel { get; set; }

    /// <summary>How long an item page waits for the list it shows; after that the page comes without it.</summary>
    [Range(100, 30000)]
    public int ItemPageTimeLimitMilliseconds { get; set; }

    /// <summary>True when <paramref name="units"/> of an item change hands within the days allowed for buying them.</summary>
    public bool IsTradedEnough(decimal? dailyVolume, decimal units) => dailyVolume * MaximumDaysToBuyMethodItems >= units;

    /// <summary>The lists by game slug.</summary>
    public Dictionary<string, ItemPriceListGameOptions> Games { get; } = new(StringComparer.Ordinal);
}
