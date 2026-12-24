using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;

/// <summary>
/// <c>ReferencePrice:SalePrices:{gameSlug}</c>: when what players lately paid takes the place of what sellers ask (decision PROD-4).
/// On the exchange of a game the cheapest offer can be far from every sale: one piece left for a multiple, or a bargain on a distant world.
/// </summary>
public sealed class SalePriceRuleOptions
{
    /// <summary>An offer counts up to this many times what players lately paid; above it the sales are the price. Null: sales always are.</summary>
    [Range(typeof(decimal), "1", "1000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    public decimal? OffersCountUpToTimesSales { get; set; }

    /// <summary>The days whose imported sales count, for an item without a median of its latest sales from the marketplaces themselves.</summary>
    [Range(1, 90)]
    public int SaleDays { get; set; } = 14;
}
