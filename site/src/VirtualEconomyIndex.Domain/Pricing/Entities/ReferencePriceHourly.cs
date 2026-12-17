namespace VirtualEconomyIndex.Domain.Pricing;

/// <summary>
/// The reference price of a variant at the start of an hour, table <c>reference_price_hourly</c>
/// (data model section 2.2). Composite primary key; no identifier, no creation time, no navigation properties.
/// </summary>
public class ReferencePriceHourly
{
    public int VariantIdentifier { get; set; }

    public DateTime BucketStartUtc { get; set; }

    public decimal? Price { get; set; }

    public byte MarketplaceCount { get; set; }

    public int TotalQuantity { get; set; }
}
