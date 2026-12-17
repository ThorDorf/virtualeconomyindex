namespace VirtualEconomyIndex.Domain.Indexes;

/// <summary>
/// A variant chosen for an index at a rebalance.
/// </summary>
/// <param name="VariantIdentifier">The variant.</param>
/// <param name="Basis">The weighting basis: the 30-day median listed market capitalisation.</param>
/// <param name="Price">The reference price at the rebalance.</param>
public sealed record WeightingCandidate(int VariantIdentifier, decimal Basis, decimal Price);
