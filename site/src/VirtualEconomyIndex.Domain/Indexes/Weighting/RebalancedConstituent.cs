namespace VirtualEconomyIndex.Domain.Indexes;

/// <summary>
/// A constituent as fixed at a rebalance (one row of <c>index_constituents</c>).
/// </summary>
/// <param name="VariantIdentifier">The variant.</param>
/// <param name="Weight">The share of the index at the rebalance.</param>
/// <param name="Units">The multiplier applied to the price: weight ÷ price, 10 decimals.</param>
/// <param name="Position">1 for the largest weight; ties by variant identifier.</param>
public sealed record RebalancedConstituent(int VariantIdentifier, decimal Weight, decimal Units, short Position);
