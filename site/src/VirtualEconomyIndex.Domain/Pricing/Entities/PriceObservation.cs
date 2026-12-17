namespace VirtualEconomyIndex.Domain.Pricing;

/// <summary>
/// One stored price or quantity change, table <c>price_observations</c> (data model section 2.2).
/// Composite primary key; no identifier, no creation time, no navigation properties (high-volume table).
/// </summary>
public class PriceObservation
{
    public int VariantIdentifier { get; set; }

    public short MarketplaceIdentifier { get; set; }

    public DateTime ObservedAtUtc { get; set; }

    public decimal? Price { get; set; }

    public int? Quantity { get; set; }
}
