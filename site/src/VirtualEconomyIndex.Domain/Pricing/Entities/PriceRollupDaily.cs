namespace VirtualEconomyIndex.Domain.Pricing;

/// <summary>
/// Daily open, high, low and close of one variant on one marketplace, table <c>price_rollups_daily</c>
/// (data model section 2.2). Composite primary key; no identifier, no creation time, no navigation properties.
/// </summary>
public class PriceRollupDaily
{
    public int VariantIdentifier { get; set; }

    public short MarketplaceIdentifier { get; set; }

    public DateOnly BucketDate { get; set; }

    public decimal? OpenPrice { get; set; }

    public decimal? HighPrice { get; set; }

    public decimal? LowPrice { get; set; }

    public decimal? ClosePrice { get; set; }

    public int? CloseQuantity { get; set; }

    public short ObservationCount { get; set; }
}
