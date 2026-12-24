using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;

/// <summary>Which items of one game the rounds ask about: <c>HigherOrLower:Games:{gameSlug}</c>.</summary>
public sealed class HigherOrLowerGameOptions
{
    /// <summary>The lowest price of an item, in United States dollars or in the currency of the game (decision URL-3).</summary>
    [Range(0.01, 1000000000)]
    public decimal MinimumPrice { get; set; } = 1m;

    /// <summary>The lowest number of marketplaces behind a price; 1 for a game whose prices come from its own exchange.</summary>
    [Range(1, 100)]
    public int MinimumMarketplaceCount { get; set; } = 2;

    /// <summary>The lowest number of listed units behind a price; 0 for a game whose exchange does not publish them.</summary>
    [Range(0, int.MaxValue)]
    public int MinimumQuantity { get; set; } = 20;

    /// <summary>The number of items the rounds are drawn from, highest listed or traded value first.</summary>
    [Range(2, 5000)]
    public int MaximumItemCount { get; set; } = 400;

    /// <summary>
    /// While no finished day has enough prices, a round starts on the first hour of the day with this many items
    /// (<see cref="HigherOrLowerRoundReader.FirstRoundDate"/>).
    /// </summary>
    [Range(2, 5000)]
    public int FirstRoundMinimumItemCount { get; set; } = 100;

    /// <summary>Whether an item without a picture is left out. False for a game whose pictures the site does not show.</summary>
    public bool RequiresPicture { get; set; } = true;

    /// <summary>Whether the pictures of the game have a background of their own, 3 to 2 in the middle of their 4 to 3 box.</summary>
    public bool PicturesHaveBackground { get; set; }

    /// <summary>The sources of daily trades that choose the items, most traded value first. Empty when listed value chooses them.</summary>
    public IList<string> TradeSourceNames { get; } = [];

    /// <summary>The number of days before a round whose trades count.</summary>
    [Range(1, 90)]
    public int TradeDayCount { get; set; } = 7;

    /// <summary>The lowest average number of units traded a day.</summary>
    [Range(0, int.MaxValue)]
    public int MinimumTradesPerDay { get; set; }
}
