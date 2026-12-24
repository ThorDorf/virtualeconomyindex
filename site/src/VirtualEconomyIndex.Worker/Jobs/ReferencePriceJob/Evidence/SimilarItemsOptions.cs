using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob.Evidence;

/// <summary>
/// <c>PriceEvidence:Games:{gameSlug}:SimilarItems:{start of the market name}</c>: items whose names differ only in the words between the last
/// brackets cost about the same. What fewer than <see cref="PriceEvidenceOptions.OffersOutweighSales"/> sellers ask far above the others is no price.
/// </summary>
public sealed class SimilarItemsOptions
{
    /// <summary>A price above this many times the middle one of the others needs evidence.</summary>
    [Range(1.0, 100.0)]
    public decimal MaximumFactor { get; set; } = 2m;

    /// <summary>Below this price a difference of a few cents is already a multiple, so nothing is compared.</summary>
    [Range(0.0, 1_000_000.0)]
    public decimal MinimumPrice { get; set; }

    /// <summary>With fewer others on sale there is nothing to compare with.</summary>
    [Range(1, 1_000)]
    public int MinimumOthers { get; set; } = 3;
}
