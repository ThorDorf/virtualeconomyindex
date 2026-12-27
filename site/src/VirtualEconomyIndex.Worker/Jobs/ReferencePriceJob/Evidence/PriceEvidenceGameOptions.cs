using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob.Evidence;

/// <summary><c>PriceEvidence:Games:{gameSlug}</c>.</summary>
public sealed class PriceEvidenceGameOptions
{
    /// <summary>A price above this, in the currency of the game's prices, needs evidence.</summary>
    [Range(typeof(decimal), "0", "1000000000000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    public decimal EvidenceNeededAbove { get; set; }

    /// <summary>Whether different offers on two marketplaces are evidence for an item without known sales. Not in a game in which players ask joke prices everywhere.</summary>
    public bool MarketplacesAreEvidence { get; set; } = true;

    /// <summary>
    /// Whether one copy of one seller is no price for an item without known sales, and neither is a price far above the last close that only one
    /// seller asks. Only in a game with several independent marketplaces: elsewhere there is never a second seller to confirm a price.
    /// </summary>
    public bool OnlySellerNeedsEvidence { get; set; }

    /// <summary>Groups of items that cost about the same, such as the colours of one graffiti, by the start of their market names.</summary>
    public Dictionary<string, SimilarItemsOptions> SimilarItems { get; init; } = new(StringComparer.Ordinal);

    /// <summary>
    /// The last known sale of items that are hardly ever sold, by market name. It is used while there is no newer sale in
    /// <see cref="PriceEvidenceOptions.SalesDays"/>, for a price near it and against one far above it.
    /// </summary>
    public Dictionary<string, KnownSaleOptions> KnownSales { get; init; } = new(StringComparer.Ordinal);
}
