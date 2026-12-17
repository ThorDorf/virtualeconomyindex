namespace VirtualEconomyIndex.Domain.Indexes;

/// <summary>
/// One value of an index for one hourly or daily period (table <c>index_values</c>, composite primary key).
/// </summary>
public sealed class IndexValue
{
    public short IndexIdentifier { get; set; }

    public IndexValueGranularity Granularity { get; set; }

    public DateTime PeriodStartUtc { get; set; }

    public decimal Value { get; set; }

    public decimal? OpenValue { get; set; }

    public decimal? HighValue { get; set; }

    public decimal? LowValue { get; set; }

    public decimal CoveragePercent { get; set; }

    public short ConstituentCount { get; set; }

    public bool IsFinal { get; set; }
}
