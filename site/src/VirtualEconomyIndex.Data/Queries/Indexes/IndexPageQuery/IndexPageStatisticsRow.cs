#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Indexes;

/// <summary>The row of the single aggregate statement over <c>index_values</c>; the property names are the column aliases.</summary>
internal sealed class IndexPageStatisticsRow
{
    public int DailyCloseCount { get; set; }

    public decimal? HighestValue { get; set; }

    public DateTime? HighestAtUtc { get; set; }

    public decimal? LowestValue { get; set; }

    public DateTime? LowestAtUtc { get; set; }

    public decimal? ValueSevenDaysAgo { get; set; }

    public decimal? ValueThirtyDaysAgo { get; set; }

    public decimal? ValueOneYearAgo { get; set; }
}
