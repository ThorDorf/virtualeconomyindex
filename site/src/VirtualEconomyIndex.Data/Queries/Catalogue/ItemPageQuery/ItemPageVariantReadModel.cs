namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// One variant with the numbers of its <c>reference_prices</c> row. <see cref="ReferencePrice"/> and <see cref="LowestPrice"/>
/// are <c>null</c> when the variant has no price; <see cref="LowestPrice"/> is also <c>null</c> when the listing summary behind
/// it is older than <c>Freshness:ExpiredAfterMinutes</c> (PROD-5).
/// </summary>
public sealed record ItemPageVariantReadModel(
    int Identifier,
    string Slug,
    string Label,
    string? AttributesJson,
    PriceReadModel? ReferencePrice,
    PriceReadModel? LowestPrice,
    int MarketplaceCount,
    decimal? SpreadPercent,
    decimal? ChangePercent24Hours,
    decimal? ChangePercent7Days,
    decimal? ChangePercent30Days,
    int? LiquidityScore,
    int TotalQuantity,
    decimal ListedValue)
{
    /// <summary>Whether the reference price is what players lately paid, not what sellers ask.</summary>
    public bool IsPriceFromSales { get; init; }

    /// <summary>The number of days with a stored reference price.</summary>
    public int HistoryDays { get; init; }

    /// <summary>The lowest daily close of the stored history; <c>null</c> without history.</summary>
    public decimal? HistoryLowPrice { get; init; }

    /// <summary>The highest daily close of the stored history; <c>null</c> without history.</summary>
    public decimal? HistoryHighPrice { get; init; }

    /// <summary>False when the variant's own page is <c>Hidden</c> or has no state: it answers 404, so nothing may link to it.</summary>
    public bool IsPageServed { get; init; }
}
