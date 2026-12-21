using VirtualEconomyIndex.Domain.Calculators.FloatRange;

namespace VirtualEconomyIndex.Domain.Calculators.TradeUpContract;

/// <summary>One possible result of a trade-up contract.</summary>
/// <param name="ItemKey">The candidate's item key.</param>
/// <param name="Name">The candidate's display name.</param>
/// <param name="CollectionKey">The candidate's collection.</param>
/// <param name="ProbabilityPercent">The chance of this outcome in percent, unrounded.</param>
/// <param name="OutputFloat">The float the outcome would have, unrounded.</param>
/// <param name="WearBand">The exterior of <paramref name="OutputFloat"/>.</param>
/// <param name="PriceCents">The outcome's price in cents (after the Steam fee when that option is on), or null when not priced.</param>
public sealed record TradeUpOutcome(
    string ItemKey,
    string Name,
    string CollectionKey,
    decimal ProbabilityPercent,
    decimal OutputFloat,
    WearBand WearBand,
    long? PriceCents);
