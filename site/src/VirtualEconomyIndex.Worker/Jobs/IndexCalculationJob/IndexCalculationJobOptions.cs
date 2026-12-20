using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob;

/// <summary>
/// The thresholds of the section <c>Indexes</c> (architecture section 8) that the index value uses. The definitions under
/// <c>Indexes:Definitions</c> are read per index through <see cref="Contracts.IndexDefinitionOptions"/>.
/// </summary>
public sealed class IndexCalculationJobOptions
{
    public const string SectionName = "Indexes";

    /// <summary><c>Indexes:MinimumCoveragePercent</c>: below this share of weight with a current reference price the value is not published (default 90).</summary>
    [Range(0, 100)]
    public int MinimumCoveragePercent { get; set; } = 90;

    /// <summary><c>Indexes:DecimalPlaces</c>: rounding of index values (default 2, PROD-3); the column holds 4 decimals.</summary>
    [Range(0, 4)]
    public int DecimalPlaces { get; set; } = 2;

    /// <summary><c>Indexes:MaximumCarryForwardDays</c>: how old a daily close may be to stand in for a missing reference price (default 7).</summary>
    [Range(0, 365)]
    public int MaximumCarryForwardDays { get; set; } = 7;
}
