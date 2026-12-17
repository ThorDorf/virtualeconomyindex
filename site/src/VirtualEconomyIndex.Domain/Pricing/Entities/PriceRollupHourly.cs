namespace VirtualEconomyIndex.Domain.Pricing;

/// <summary>
/// Hourly open, high, low and close of one variant on one marketplace, table <c>price_rollups_hourly</c>
/// (data model section 2.2). Composite primary key; no identifier, no creation time, no navigation properties.
/// </summary>
public class PriceRollupHourly
{
    public int VariantIdentifier { get; set; }

    public short MarketplaceIdentifier { get; set; }

    public DateTime BucketStartUtc { get; set; }

    public decimal? OpenPrice { get; set; }

    public decimal? HighPrice { get; set; }

    public decimal? LowPrice { get; set; }

    public decimal? ClosePrice { get; set; }

    public int? CloseQuantity { get; set; }

    public short ObservationCount { get; set; }
}
