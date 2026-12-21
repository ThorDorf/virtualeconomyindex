using VirtualEconomyIndex.Domain.SourceHistory;

namespace VirtualEconomyIndex.Domain.Pricing;

/// <summary>
/// The daily reference price of a variant, table <c>reference_price_daily</c> (data model section 2.2).
/// Composite primary key; no identifier, no creation time, no navigation properties.
/// </summary>
public class ReferencePriceDaily
{
    public int VariantIdentifier { get; set; }

    public DateOnly PriceDate { get; set; }

    public decimal? OpenPrice { get; set; }

    public decimal? HighPrice { get; set; }

    public decimal? LowPrice { get; set; }

    public decimal? ClosePrice { get; set; }

    public byte MarketplaceCount { get; set; }

    public int TotalQuantity { get; set; }

    public decimal ListedValue { get; set; }

    public HistoryBasis HistoryBasis { get; set; }
}
