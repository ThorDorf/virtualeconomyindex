namespace VirtualEconomyIndex.Data.Queries.Indexes;

/// <summary>One hourly value or daily close of an index. The open, high and low values are null for hourly values.</summary>
public sealed record IndexValuePointReadModel(
    DateTime PeriodStartUtc,
    decimal Value,
    decimal? OpenValue,
    decimal? HighValue,
    decimal? LowValue,
    decimal CoveragePercent,
    bool IsFinal);
