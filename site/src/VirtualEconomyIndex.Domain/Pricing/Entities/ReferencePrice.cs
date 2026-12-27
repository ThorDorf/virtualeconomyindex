namespace VirtualEconomyIndex.Domain.Pricing;

/// <summary>
/// The one neutral reference price of a variant, table <c>reference_prices</c> (data model section 2.2).
/// Primary key: variant.
/// </summary>
public class ReferencePrice
{
    public int VariantIdentifier { get; set; }

    public decimal? Price { get; set; }

    /// <summary>Whether <see cref="Price"/> is what players lately paid, not what sellers ask (decision PROD-4).</summary>
    public bool IsFromSales { get; set; }

    public decimal? LowestPrice { get; set; }

    public decimal? HighestPrice { get; set; }

    public short? LowestMarketplaceIdentifier { get; set; }

    public byte MarketplaceCount { get; set; }

    public decimal? SpreadPercent { get; set; }

    public int TotalQuantity { get; set; }

    public decimal ListedValue { get; set; }

    public decimal? ChangePercent24Hours { get; set; }

    public decimal? ChangePercent7Days { get; set; }

    public decimal? ChangePercent30Days { get; set; }

    public byte? LiquidityScore { get; set; }

    public DateTime PriceChangedAtUtc { get; set; }

    public DateTime CalculatedAtUtc { get; set; }

    public Marketplace? LowestMarketplace { get; set; }
}
