namespace VirtualEconomyIndex.Ingestion.Shared;

public sealed record MarketplaceObservation(
    string MarketHashName,
    string? ExternalItemIdentifier,
    decimal? LowestPrice,
    string CurrencyCode,
    int? Quantity,
    decimal? MedianPrice,
    decimal? HighestBuyOrderPrice,
    int? SalesCountLast24Hours,
    string? ListingUrl,
    DateTime ObservedAtUtc,
    string? NextResumeCursor);
