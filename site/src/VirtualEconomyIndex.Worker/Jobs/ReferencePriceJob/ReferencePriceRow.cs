namespace VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;

/// <summary>
/// The columns of one <c>reference_prices</c> row that <see cref="ReferencePriceJob"/> writes. The change columns and
/// <c>liquidity_score</c> are not written here (ING-031). <c>price_changed_at_utc</c> is set to <see cref="CalculatedAtUtc"/>
/// for a new row and when <see cref="Price"/> differs from the stored price; otherwise it is kept.
/// <c>IsFromSales</c>: the price is what players lately paid (<see cref="SalePriceRuleOptions"/>); the other columns still describe the offers.
/// </summary>
public sealed record ReferencePriceRow(
    int VariantIdentifier,
    decimal? Price,
    decimal? LowestPrice,
    decimal? HighestPrice,
    short? LowestMarketplaceIdentifier,
    byte MarketplaceCount,
    decimal? SpreadPercent,
    int TotalQuantity,
    decimal ListedValue,
    DateTime CalculatedAtUtc,
    bool IsFromSales = false);
