using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Ingestion.Connectors.HypixelSkyBlock;

/// <summary>The keys of <c>Connectors:HypixelSkyBlock</c> that only this connector reads.</summary>
public sealed class HypixelSkyBlockOptions
{
    public const string SectionName = "Connectors:HypixelSkyBlock";

    /// <summary>All products of the Bazaar, relative to the base address.</summary>
    [Required]
    public string BazaarPath { get; set; } = string.Empty;

    /// <summary>The code of the game currency (<c>currencies.code</c>) the prices are in.</summary>
    [Required]
    [RegularExpression("[A-Z]{4,10}")]
    public string CurrencyCode { get; set; } = string.Empty;

    /// <summary>
    /// The least instant purchases in the last seven days for a product to have a price. Of a product that hardly anybody buys, the
    /// cheapest offer can be a wish: one was offered at 249 million coins with the best buy order at 17 million.
    /// </summary>
    [Range(1, 1_000_000)]
    public int MinimumWeeklyPurchases { get; set; }

    /// <summary>When the source was last updated longer ago than this, the poll fails and passes on no prices.</summary>
    [Range(1, 1440)]
    public int MaximumMinutesBehind { get; set; }
}
