namespace VirtualEconomyIndex.Data.Tests.Context;

public sealed class NamingProbeEntity
{
    public long Identifier { get; set; }

    public string MarketHashName { get; set; } = string.Empty;

    public decimal LowestPrice { get; set; }

    public decimal? HighestBuyOrderPrice { get; set; }

    public int SalesCountLast24Hours { get; set; }

    public DateTime ObservedAtUtc { get; set; }

    public string ExplicitlyNamedColumn { get; set; } = string.Empty;
}
