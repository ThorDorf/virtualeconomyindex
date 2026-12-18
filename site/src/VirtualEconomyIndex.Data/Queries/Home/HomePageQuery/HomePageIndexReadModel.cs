namespace VirtualEconomyIndex.Data.Queries.Home;

/// <summary>A live index with its change against the previous close and the last 90 daily values in ascending date order.</summary>
public sealed record HomePageIndexReadModel(
    string Slug,
    string Name,
    decimal? Value,
    decimal? PreviousCloseValue,
    decimal? ChangePercent,
    IReadOnlyList<SparklinePointReadModel> Sparkline);
