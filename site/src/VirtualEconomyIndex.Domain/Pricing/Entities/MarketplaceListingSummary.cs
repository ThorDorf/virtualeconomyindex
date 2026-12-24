namespace VirtualEconomyIndex.Domain.Pricing;

/// <summary>
/// The latest state of one variant on one marketplace, table <c>marketplace_listing_summaries</c>
/// (data model section 2.2). Primary key: variant and marketplace.
/// </summary>
public class MarketplaceListingSummary
{
    public int VariantIdentifier { get; set; }

    public short MarketplaceIdentifier { get; set; }

    public decimal? LowestPrice { get; set; }

    public int? Quantity { get; set; }

    public decimal? MedianPrice { get; set; }

    public decimal? HighestBuyOrderPrice { get; set; }

    public int? SalesCountLast24Hours { get; set; }

    public string? ListingUrl { get; set; }

    /// <summary>When a player saw the price, for a source whose prices are uploaded by players; else null. <see cref="LastSeenAtUtc"/> is when the source last gave it to us.</summary>
    public DateTime? ReportedAtUtc { get; set; }

    public DateTime LastChangedAtUtc { get; set; }

    public DateTime LastSeenAtUtc { get; set; }

    public Marketplace? Marketplace { get; set; }
}
