namespace VirtualEconomyIndex.Data.Seeding;

/// <summary>The current lowest ask of one variant on one marketplace, as the listing summary holds it.</summary>
internal sealed record SampleMarketplaceAsk(
    short MarketplaceIdentifier,
    decimal Price,
    int Quantity,
    decimal MedianPrice,
    decimal? HighestBuyOrderPrice,
    int? SalesCountLast24Hours,
    DateTime LastChangedAtUtc);
