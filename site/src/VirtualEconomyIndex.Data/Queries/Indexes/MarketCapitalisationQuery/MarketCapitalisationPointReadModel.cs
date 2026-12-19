#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Indexes;
#pragma warning restore IDE0130

/// <summary>One capitalisation snapshot. <see cref="EstimatedCapitalisation"/> is <c>null</c> until the supply of the scope is known.</summary>
public sealed record MarketCapitalisationPointReadModel(
    DateTime SnapshotAtUtc,
    bool IsDailyClose,
    decimal ListedValue,
    decimal? EstimatedCapitalisation,
    int VariantCount,
    int PricedVariantCount);
