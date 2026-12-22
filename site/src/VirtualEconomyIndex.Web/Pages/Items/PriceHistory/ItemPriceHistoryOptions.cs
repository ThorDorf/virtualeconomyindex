using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Items.PriceHistory;

/// <summary>The <c>ItemPriceHistory</c> configuration section (task WEB-021): the methodology page of each statistic tile.</summary>
public sealed class ItemPriceHistoryOptions
{
    public const string SectionName = "ItemPriceHistory";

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
