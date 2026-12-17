using System.Text.Json.Serialization;

namespace VirtualEconomyIndex.Ingestion.Connectors.SteamCommunityMarket;

/// <summary>
/// One element of <c>results</c>. Only the three fields the connector needs are read: <c>sell_price_text</c> is never
/// parsed and <c>asset_description</c> is discarded.
/// </summary>
internal sealed record SteamCommunityMarketSearchResult(
    [property: JsonPropertyName("hash_name")] string? HashName,
    [property: JsonPropertyName("sell_listings")] int? SellListings,
    [property: JsonPropertyName("sell_price")] long? SellPrice);
