namespace VirtualEconomyIndex.Domain.Indexes;

/// <summary>
/// One constituent of an index with the price used for its value (product specification section 4.2).
/// </summary>
/// <param name="VariantIdentifier">The variant.</param>
/// <param name="Units">The units fixed at the last rebalance (<c>index_constituents.units</c>), at least 0.</param>
/// <param name="Weight">The weight fixed at the last rebalance (<c>index_constituents.weight</c>), between 0 and 1.</param>
/// <param name="Price">
/// The reference price when <paramref name="IsFresh"/> is true; otherwise the last known reference price, or <c>null</c> when the
/// variant has never had one. Greater than 0 when present.
/// </param>
/// <param name="IsFresh">True when the variant has a current reference price.</param>
/// <param name="DaysSinceLastPrice">Whole days since the variant last had a reference price, at least 0.</param>
public sealed record ConstituentPrice(int VariantIdentifier, decimal Units, decimal Weight, decimal? Price, bool IsFresh, int DaysSinceLastPrice);
