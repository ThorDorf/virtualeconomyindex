namespace VirtualEconomyIndex.Data.Queries;

/// <summary>A price shown on a page. For a reference price the marketplace members are null (data model section 7).</summary>
public sealed record PriceReadModel(
    decimal Amount,
    string CurrencyCode,
    string? MarketplaceName,
    string? MarketplaceSlug,
    DateTime ObservedAtUtc);
