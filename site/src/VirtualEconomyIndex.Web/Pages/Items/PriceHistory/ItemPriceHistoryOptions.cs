using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Items.PriceHistory;

/// <summary>The <c>ItemPriceHistory</c> configuration section (task WEB-021): the methodology page of each statistic tile.</summary>
public sealed class ItemPriceHistoryOptions
{
    public const string SectionName = "ItemPriceHistory";

    /// <summary>The longest history a graph on our own pages shows, in days (decision MON-1). What leaves our pages keeps <c>PublicData:ChartSeries:MaximumDays</c>.</summary>
    [Range(90, 3650)]
    public int MaximumDays { get; set; } = 365;

    /// <summary>A history that starts this many days late still fills its range.</summary>
    [Range(0, 30)]
    public int AllowedMissingDays { get; set; } = 4;

    [Required]
    public string LowestAskMethodologyPath { get; set; } = "/methodology/lowest-ask/";

    [Required]
    public string HighestBidMethodologyPath { get; set; } = "/methodology/highest-bid/";

    [Required]
    public string SpreadMethodologyPath { get; set; } = "/methodology/spread/";

    /// <summary>The page of the 30 day high and low (daily closes of the reference price) and of the marketplaces counted.</summary>
    [Required]
    public string ReferencePriceMethodologyPath { get; set; } = "/methodology/reference-price/";

    [Required]
    public string AllTimeHighAndLowMethodologyPath { get; set; } = "/methodology/all-time-high-and-low/";

    [Required]
    public string VolumeAndListingsMethodologyPath { get; set; } = "/methodology/volume-and-listings/";

    [Required]
    public string LiquidityScoreMethodologyPath { get; set; } = "/methodology/liquidity-score/";

    [Required]
    public string MarketCapitalisationMethodologyPath { get; set; } = "/methodology/market-capitalisation/";
}
