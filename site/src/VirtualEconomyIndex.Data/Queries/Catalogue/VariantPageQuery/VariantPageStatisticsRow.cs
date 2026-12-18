#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>One period of the statistics statement; the column names are the property names.</summary>
internal sealed class VariantPageStatisticsRow
{
    public long Days { get; init; }

    public decimal? High { get; init; }

    public decimal? Low { get; init; }

    public decimal? Average { get; init; }

    public decimal? StartClose { get; init; }

    public decimal? EndClose { get; init; }

    public long StartRowCount { get; init; }
}
