namespace VirtualEconomyIndex.Domain.Indexes;

/// <summary>
/// Thresholds of the index value (product specification section 4.2; architecture section 8).
/// </summary>
/// <param name="MinimumCoveragePercent">Below this coverage the value is not published (<c>Indexes:MinimumCoveragePercent</c>), 0 to 100.</param>
/// <param name="DecimalPlaces">Rounding of the value (<c>Indexes:DecimalPlaces</c>, PROD-3), 0 to 28.</param>
/// <param name="MaximumCarryForwardDays">
/// How many days a constituent without a reference price keeps its last price before it is removed, at least 0.
/// </param>
public sealed record IndexValueRule(decimal MinimumCoveragePercent, int DecimalPlaces, int MaximumCarryForwardDays)
{
    /// <summary>The rule of the product specification: coverage 90 percent, 2 decimals, 7 days.</summary>
    public static IndexValueRule Default { get; } = new(90m, 2, 7);
}
