using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Ingestion.Connectors.RuneScapeWiki;

/// <summary>The keys of <c>Connectors:RuneScapeWiki</c> and <c>Connectors:RuneScape3Wiki</c> that only these connectors read; the options carry the name of the connector. The paths are relative to the base address.</summary>
public sealed class RuneScapeWikiOptions
{
    /// <summary>The newest instant-buy and instant-sell price of every item.</summary>
    [Required]
    public string LatestPath { get; set; } = string.Empty;

    /// <summary>The average prices and the traded volume of every item over the last 24 hours.</summary>
    [Required]
    public string DailyVolumePath { get; set; } = string.Empty;

    /// <summary>The same for one earlier day; <c>{0}</c> is its first second. Empty for a source without it.</summary>
    [RegularExpression(@".*\{0\}.*")]
    public string DayTradesPath { get; set; } = string.Empty;

    /// <summary>The average prices and the trades of every item in the newest five minutes the source has finished. Empty for a source without it.</summary>
    public string RecentTradesPath { get; set; } = string.Empty;

    /// <summary>The average buy and sell price of every item in one hour; <c>{0}</c> is its first second. Empty for a source without it.</summary>
    [RegularExpression(@".*\{0\}.*")]
    public string HourTradesPath { get; set; } = string.Empty;

    /// <summary>The item list.</summary>
    [Required]
    public string MappingPath { get; set; } = string.Empty;

    /// <summary>The daily series of one item; <c>{0}</c> is the item identifier.</summary>
    [Required]
    [RegularExpression(@".*\{0\}.*")]
    public string DailySeriesPath { get; set; } = string.Empty;

    /// <summary>The guide price of each day of one item since the exchange opened; <c>{0}</c> is the item identifier. Empty for a game whose daily series reaches back far enough.</summary>
    [RegularExpression(@"https://.*\{0\}.*")]
    public string GuideSeriesUrl { get; set; } = string.Empty;

    /// <summary>The guide price and the trades of each day of one item since the exchange opened, for the price history pages; <c>{0}</c> is the item identifier. Empty for a game without them.</summary>
    [RegularExpression(@"https://.*\{0\}.*")]
    public string GuideHistoryUrl { get; set; } = string.Empty;

    /// <summary>The guide prices of now for many items at once; <c>{0}</c> are the item identifiers.</summary>
    [RegularExpression(@"https://.*\{0\}.*")]
    public string LatestGuidePricesUrl { get; set; } = string.Empty;

    /// <summary>What stands between two identifiers in <see cref="LatestGuidePricesUrl"/>.</summary>
    [Required]
    public string LatestGuidePricesSeparator { get; set; } = "|";

    /// <summary>The page of an item on the wiki, which every shown price links to; <c>{0}</c> is the item identifier.</summary>
    [Required]
    [RegularExpression(@".*\{0\}.*")]
    public string ItemUrlTemplate { get; set; } = string.Empty;

    /// <summary>The code of the game currency (<c>currencies.code</c>) the prices are in.</summary>
    [Required]
    [RegularExpression("[A-Z]{3,10}")]
    public string CurrencyCode { get; set; } = string.Empty;

    /// <summary>A price is the last trade of the item; one older than this many hours is not a current price (decision PROD-5).</summary>
    [Range(1, 8760)]
    public int MaximumPriceAgeHours { get; set; }
}
