namespace VirtualEconomyIndex.Ingestion.Shared;

/// <summary>
/// One price as a source gives it. <see cref="ObservedAtUtc"/> is when the source gave it to us; <see cref="ReportedAtUtc"/> is
/// when a player saw it, for a source whose prices are uploaded by players, else null.
/// </summary>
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
    string? NextResumeCursor,
    DateTime? ReportedAtUtc = null);
