namespace VirtualEconomyIndex.Domain.Indexes;

/// <summary>
/// Listed and estimated capitalisation of a scope at one moment (table <c>market_capitalisation_snapshots</c>, composite primary key).
/// </summary>
public sealed class MarketCapitalisationSnapshot
{
    public CapitalisationScopeType ScopeType { get; set; }

    public int ScopeIdentifier { get; set; }

    public DateTime SnapshotAtUtc { get; set; }

    public bool IsDailyClose { get; set; }

    public decimal ListedValue { get; set; }

    public decimal? EstimatedCapitalisation { get; set; }

    public int VariantCount { get; set; }

    public int PricedVariantCount { get; set; }
}
