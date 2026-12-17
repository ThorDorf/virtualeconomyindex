namespace VirtualEconomyIndex.Domain.Indexes;

/// <summary>
/// The value of an index at one moment.
/// </summary>
/// <param name="Value">
/// Σ units × price ÷ divisor, rounded to the rule's decimals; <c>null</c> when coverage is below the minimum or a constituent has no
/// price at all.
/// </param>
/// <param name="CoveragePercent">Sum of the weights of the constituents with a current reference price × 100, 2 decimals.</param>
/// <param name="ConstituentCount">The number of constituents the value was calculated from.</param>
/// <param name="ConstituentsToRemove">
/// The variants without a current reference price for more than the maximum carry-forward days, in input order.
/// </param>
public sealed record IndexValueResult(decimal? Value, decimal CoveragePercent, short ConstituentCount, IReadOnlyList<int> ConstituentsToRemove);
