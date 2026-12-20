using System.Text.Json.Serialization;

namespace VirtualEconomyIndex.Ingestion.History.SkinportSalesHistory;

/// <summary>One element of the <c>/v1/sales/history</c> response; fields the client does not store are ignored.</summary>
public sealed record SkinportSalesHistoryItem(
    [property: JsonPropertyName("market_hash_name")] string? MarketHashName,
    [property: JsonPropertyName("currency")] string? Currency,
    [property: JsonPropertyName("last_24_hours")] SkinportSalesHistoryWindow? Last24Hours,
    [property: JsonPropertyName("last_7_days")] SkinportSalesHistoryWindow? Last7Days,
    [property: JsonPropertyName("last_30_days")] SkinportSalesHistoryWindow? Last30Days,
    [property: JsonPropertyName("last_90_days")] SkinportSalesHistoryWindow? Last90Days);

/// <summary>Statistics of one window; prices are null when the volume is 0.</summary>
public sealed record SkinportSalesHistoryWindow(
    [property: JsonPropertyName("min")] decimal? Minimum,
    [property: JsonPropertyName("max")] decimal? Maximum,
    [property: JsonPropertyName("avg")] decimal? Average,
    [property: JsonPropertyName("median")] decimal? Median,
    [property: JsonPropertyName("volume")] int? Volume);
