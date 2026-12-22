using System.Text.Json.Serialization;

namespace VirtualEconomyIndex.Ingestion.Connectors.SteamCommunityMarket;

/// <summary>One <c>market/priceoverview</c> response. Prices are display text such as <c>$1,234.56</c>; <c>volume</c> is sales in 24 hours, not listings.</summary>
internal sealed record SteamCommunityMarketPriceOverview(
    [property: JsonPropertyName("success")] bool Success,
    [property: JsonPropertyName("lowest_price")] string? LowestPrice,
    [property: JsonPropertyName("volume")] string? Volume,
    [property: JsonPropertyName("median_price")] string? MedianPrice);
