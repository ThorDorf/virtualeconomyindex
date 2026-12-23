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

    /// <summary><c>Indexes:MaximumUnconfirmedChangePercent</c>: a price further than this from the closes before it waits for a second day (<see cref="Domain.Indexes.SteadyPrice"/>, default 25).</summary>
    [Range(1, 1000)]
    public int MaximumUnconfirmedChangePercent { get; set; } = 25;

    /// <summary><c>Indexes:MaximumComparableChangePercent</c>: a direct value further than this from the previous daily close shows no change (<see cref="Domain.Indexes.ComparableClose"/>, default 8).</summary>
    [Range(1, 100)]
    public int MaximumComparableChangePercent { get; set; } = 8;
}
