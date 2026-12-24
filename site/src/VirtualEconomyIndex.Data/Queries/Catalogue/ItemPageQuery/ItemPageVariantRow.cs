namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>A variant joined to its reference price, the cheapest marketplace and that marketplace's listing summary.</summary>
internal sealed class ItemPageVariantRow
{
    public int Identifier { get; init; }

    public string Slug { get; init; } = string.Empty;

    public string Label { get; init; } = string.Empty;

    public string? AttributesJson { get; init; }

    public bool HasReferencePriceRow { get; init; }

    public decimal? ReferencePrice { get; init; }

    public DateTime? CalculatedAtUtc { get; init; }

    public decimal? LowestPrice { get; init; }

    public string? LowestMarketplaceName { get; init; }

    public string? LowestMarketplaceSlug { get; init; }

    public string? LowestMarketplaceCurrencyCode { get; init; }

    public DateTime? LowestLastSeenAtUtc { get; init; }

    public int? MarketplaceCount { get; init; }

    public decimal? SpreadPercent { get; init; }

    public decimal? ChangePercent24Hours { get; init; }

    public decimal? ChangePercent7Days { get; init; }

    public decimal? ChangePercent30Days { get; init; }

    public int? LiquidityScore { get; init; }

    public int? TotalQuantity { get; init; }

    public decimal? ListedValue { get; init; }

    public bool? IsPriceFromSales { get; init; }

    public int HistoryDays { get; init; }

    public decimal? HistoryLowPrice { get; init; }

    public decimal? HistoryHighPrice { get; init; }

    public bool IsPageServed { get; init; }
}
