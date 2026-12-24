using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.ContainerValuationJob;

/// <summary>
/// The section <c>ContainerValuation</c> (task ING-034; product specification section 4.1): the thresholds of the case
/// expected value of <see cref="ContainerValuationJob"/>.
/// </summary>
public sealed class ContainerValuationJobOptions
{
    public const string SectionName = "ContainerValuation";

    /// <summary>
    /// <c>ContainerValuation:MaximumCloseAgeDays</c>: a variant without a reference price uses its newest daily close when the
    /// close is at most this many days old (default 7).
    /// </summary>
    [Range(0, 3650)]
    public int MaximumCloseAgeDays { get; set; } = 7;

    /// <summary>
    /// <c>ContainerValuation:MinimumPricedSharePercent</c>: the share of openings, in percent, whose outcome must have a
    /// price; below it no expected value is written (default 90).
    /// </summary>
    [Range(typeof(decimal), "0", "100")]
    public decimal MinimumPricedSharePercent { get; set; } = 90m;

    /// <summary>
    /// <c>ContainerValuation:MinimumPricedSharePercentPerRarity</c>: the same share within every single rarity (default 50).
    /// Knives and gloves are few openings but much of the value, so a case with most of them unpriced gets no value.
    /// </summary>
    [Range(typeof(decimal), "0", "100")]
    public decimal MinimumPricedSharePercentPerRarity { get; set; } = 50m;

    /// <summary>
    /// <c>ContainerValuation:KeyPrice</c>: what the key of a case costs in the game, in dollars (default 2.49). A key's market
    /// price is never used: only old keys can still be traded, and collectors pay ten times as much for them.
    /// </summary>
    [Range(typeof(decimal), "0", "1000000")]
    public decimal KeyPrice { get; set; } = 2.49m;
}
