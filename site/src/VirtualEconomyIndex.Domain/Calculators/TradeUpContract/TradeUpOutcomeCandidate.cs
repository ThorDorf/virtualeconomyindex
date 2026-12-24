using VirtualEconomyIndex.Domain.Calculators.FloatRange;

namespace VirtualEconomyIndex.Domain.Calculators.TradeUpContract;

/// <summary>An item one rarity above the inputs, of the same StatTrak kind, that a trade-up contract can produce.</summary>
/// <param name="ItemKey">Identifies the item, for example its slug.</param>
/// <param name="Name">The item's display name, used to order outcomes of equal probability.</param>
/// <param name="CollectionKey">The collection the item belongs to.</param>
/// <param name="MinimumFloat">The lowest float the item can have; null when unknown: the outcome then has its chance but no float, exterior or price.</param>
/// <param name="MaximumFloat">The highest float the item can have; null when unknown.</param>
/// <param name="ReferencePriceCentsByWearBand">The reference price in cents of each exterior; a missing or null entry means not priced.</param>
public sealed record TradeUpOutcomeCandidate(
    string ItemKey,
    string Name,
    string CollectionKey,
    decimal? MinimumFloat,
    decimal? MaximumFloat,
    IReadOnlyDictionary<WearBand, long?> ReferencePriceCentsByWearBand);
