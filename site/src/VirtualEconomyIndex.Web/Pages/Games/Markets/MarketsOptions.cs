using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Games.Markets;

/// <summary>The settings of <c>/{game}/markets/</c>, section <c>Markets</c>.</summary>
public sealed class MarketsOptions
{
    public const string SectionName = "Markets";

    /// <summary>The games whose items are sold for real money on several marketplaces.</summary>
    public IList<string> GameSlugs { get; } = [];

    [Range(0.01, 1_000_000)]
    public decimal MinimumPrice { get; set; }

    /// <summary>The pieces a marketplace must have for sale: one odd offer is not the price of an item.</summary>
    [Range(1, 1_000)]
    public int MinimumQuantity { get; set; }

    /// <summary>The pieces for sale on all marketplaces together: an item hardly anybody sells has no price to compare.</summary>
    [Range(1, 100_000)]
    public int MinimumTotalQuantity { get; set; }

    [Range(0, 100)]
    public decimal MinimumGapPercent { get; set; }

    /// <summary>A larger gap is a wrong price, not a bargain, and is never shown.</summary>
    [Range(1, 60)]
    public decimal MaximumGapPercent { get; set; }

    /// <summary>How far a price may lie from the reference price of its item.</summary>
    [Range(1, 100)]
    public decimal MaximumReferenceDistancePercent { get; set; }

    /// <summary>How far above the reference price a trade may sell: where everybody asks far more than elsewhere, nobody buys.</summary>
    [Range(0, 100)]
    public decimal MaximumSaleAboveReferencePercent { get; set; }

    [Range(1, 10_000)]
    public int MaximumAgeMinutes { get; set; }

    [Range(1, 100)]
    public int ItemCount { get; set; }

    /// <summary>The gaps on the start page of the game.</summary>
    [Range(1, 20)]
    public int HubItemCount { get; set; }
}
