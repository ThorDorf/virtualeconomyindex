namespace VirtualEconomyIndex.Domain.Calculators.TradeUpContract;

/// <summary>One of the ten items put into a trade-up contract (product specification section 5.6).</summary>
/// <param name="VariantKey">Identifies the input variant, for example its slug.</param>
/// <param name="CollectionKey">Identifies the collection of the input; outcomes come from the same collections.</param>
/// <param name="RarityRank">The rank of the input's rarity; all ten inputs must share it.</param>
/// <param name="IsStatTrak">True for a StatTrak variant.</param>
/// <param name="IsSouvenir">True for a Souvenir variant, which cannot be traded up.</param>
/// <param name="FloatValue">The input's float, inside its own range.</param>
/// <param name="MinimumFloat">The lowest float the input's item can have.</param>
/// <param name="MaximumFloat">The highest float the input's item can have.</param>
/// <param name="PriceCents">What the input costs, in cents (at least 1).</param>
public sealed record TradeUpInput(
    string VariantKey,
    string CollectionKey,
    int RarityRank,
    bool IsStatTrak,
    bool IsSouvenir,
    decimal FloatValue,
    decimal MinimumFloat,
    decimal MaximumFloat,
    long PriceCents);
