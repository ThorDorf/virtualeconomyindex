namespace VirtualEconomyIndex.Domain.Indexes;

/// <summary>
/// The constituents and divisor of an index after a rebalance.
/// </summary>
/// <param name="Constituents">The constituents, in the order of the candidates.</param>
/// <param name="Divisor">The divisor that makes Σ units × price ÷ divisor equal the value at the rebalance.</param>
public sealed record RebalanceResult(IReadOnlyList<RebalancedConstituent> Constituents, decimal Divisor);
