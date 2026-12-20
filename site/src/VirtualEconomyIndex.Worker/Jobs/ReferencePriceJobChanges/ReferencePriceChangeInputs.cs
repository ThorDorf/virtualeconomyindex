namespace VirtualEconomyIndex.Worker.Jobs.ReferencePriceJobChanges;

/// <summary>The current <c>reference_prices</c> values the change step needs for one variant.</summary>
public sealed record ReferencePriceCurrentRow(
    int VariantIdentifier,
    decimal? Price,
    int TotalQuantity,
    int MarketplaceCount,
    decimal? SpreadPercent);

/// <summary>The sum of <c>sales_count_last_24_hours</c> over the eligible summaries of one variant; absent when no marketplace reports it.</summary>
public sealed record ReferencePriceVolumeRow(int VariantIdentifier, decimal SalesCountLast24Hours);

/// <summary>A value of <c>reference_price_hourly.price</c> or <c>reference_price_daily.close_price</c> of one variant.</summary>
public sealed record ReferencePriceHistoryRow(int VariantIdentifier, decimal Price);

/// <summary>The three change columns and the liquidity score to write for one variant; null clears the column.</summary>
public sealed record ReferencePriceChangeRow(
    int VariantIdentifier,
    decimal? ChangePercent24Hours,
    decimal? ChangePercent7Days,
    decimal? ChangePercent30Days,
    byte? LiquidityScore);
