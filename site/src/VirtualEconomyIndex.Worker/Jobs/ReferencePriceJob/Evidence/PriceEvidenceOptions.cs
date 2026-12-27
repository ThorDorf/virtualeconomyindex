using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob.Evidence;

/// <summary>The section <c>PriceEvidence</c>: when a price needs more than one offer behind it (<see cref="PriceEvidenceFilter"/>).</summary>
public sealed class PriceEvidenceOptions
{
    public const string SectionName = "PriceEvidence";

    /// <summary>A change of more than this from the stored price, up or down, waits for a second reading.</summary>
    [Range(1, 100000)]
    public decimal JumpPercent { get; set; } = 50m;

    /// <summary>Below this price a jump does not wait, and sales or a missing second seller do not count against a price: for the cheapest items half the price is one cent.</summary>
    [Range(typeof(decimal), "0", "1000000000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    public decimal JumpMinimumPrice { get; set; } = 1m;

    /// <summary>The second reading is at least this much later than the first.</summary>
    [Range(1, 1440)]
    public int ConfirmAfterMinutes { get; set; } = 30;

    /// <summary>A sale or a buy order is evidence for a price up to this many times its own.</summary>
    [Range(typeof(decimal), "1", "1000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    public decimal EvidenceFactor { get; set; } = 3m;

    /// <summary>The days that a sale counts as evidence.</summary>
    [Range(1, 365)]
    public int SalesDays { get; set; } = 365;

    /// <summary>
    /// From this many different offers on, the sales do not count: Steam's wallet limit keeps the sales of the dearest items far below
    /// what they cost everywhere else.
    /// </summary>
    [Range(2, 100)]
    public int OffersOutweighSales { get; set; } = 3;

    /// <summary>From this many sales in 90 days on, their median is evidence for or against a price: a single sale can be an accident.</summary>
    [Range(1, 1000)]
    public int MinimumSales { get; set; } = 2;

    /// <summary>What an only seller asks counts up to this many times the last daily close (<see cref="PriceEvidenceGameOptions.OnlySellerNeedsEvidence"/>).</summary>
    [Range(typeof(decimal), "1", "1000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    public decimal OnlySellerMaximumRise { get; set; } = 2m;

    /// <summary>By game slug. A game that is not named needs no evidence.</summary>
    public Dictionary<string, PriceEvidenceGameOptions> Games { get; init; } = new(StringComparer.Ordinal);
}
