namespace VirtualEconomyIndex.Data.Tests.ProviderVerification;

public sealed class NamingProbeRecord
{
    public long Identifier { get; set; }

    public string MarketHashName { get; set; } = string.Empty;

    public decimal LowestPrice { get; set; }

    public decimal? HighestBuyOrderPrice { get; set; }

    public int SalesCountLast24Hours { get; set; }

    public short MarketplaceIdentifier { get; set; }

    public bool IsStatTrak { get; set; }

    public DateTime ObservedAtUtc { get; set; }

    public string ExplicitlyNamed { get; set; } = string.Empty;
}
