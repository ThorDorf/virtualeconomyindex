using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Movers.List;

/// <summary>
/// The keys of the section <c>Movers</c> (architecture section 8) that the movers pages show. The movers job filters with
/// the same keys, so the eligibility paragraph names the numbers that were applied.
/// </summary>
public sealed class MoversListOptions
{
    public const string SectionName = "Movers";

    /// <summary><c>Movers:ListSize</c>: the most rows a page shows.</summary>
    [Range(1, 1000)]
    public int ListSize { get; set; } = 50;

    /// <summary><c>Movers:MinimumPrice</c>: the lowest reference price of an eligible variant.</summary>
    [Range(typeof(decimal), "0", "1000000")]
    public decimal MinimumPrice { get; set; } = 1.00m;

    /// <summary><c>Movers:MinimumMarketplaces</c>: marketplaces behind the reference price.</summary>
    [Range(1, 100)]
    public int MinimumMarketplaces { get; set; } = 3;

    /// <summary><c>Movers:MinimumLiquidityScore</c>: the lowest liquidity score of an eligible variant.</summary>
    [Range(0, 100)]
    public int MinimumLiquidityScore { get; set; } = 40;

    /// <summary><c>Movers:MinimumTradedDays</c>: by game slug, the days with trades in the last 30 that take the place of marketplaces and liquidity.</summary>
    public Dictionary<string, int> MinimumTradedDays { get; } = new(StringComparer.Ordinal);

    /// <summary><c>Movers:MinimumDailyTradedValue</c>: by game slug, what players must pay for an item on an average day.</summary>
    public Dictionary<string, decimal> MinimumDailyTradedValue { get; } = new(StringComparer.Ordinal);

    /// <summary>The methodology page of the movers lists.</summary>
    [Required]
    public string MethodologyPath { get; set; } = "/methodology/movers/";

    /// <summary>The methodology page of the change in a window.</summary>
    [Required]
    public string PriceChangeMethodologyPath { get; set; } = "/methodology/price-change/";

    /// <summary>The methodology page of the reference price.</summary>
    [Required]
    public string ReferencePriceMethodologyPath { get; set; } = "/methodology/reference-price/";

    /// <summary>The methodology page of the liquidity score.</summary>
    [Required]
    public string LiquidityScoreMethodologyPath { get; set; } = "/methodology/liquidity-score/";
}
