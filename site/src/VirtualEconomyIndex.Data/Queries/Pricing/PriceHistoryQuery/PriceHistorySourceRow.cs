#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>One stored row of any of the four source tables, reduced to what a point needs.</summary>
internal sealed record PriceHistorySourceRow(
    DateTime PeriodStartUtc,
    decimal? Open,
    decimal? High,
    decimal? Low,
    decimal? Close,
    int? Quantity,
    bool IsImported = false);
