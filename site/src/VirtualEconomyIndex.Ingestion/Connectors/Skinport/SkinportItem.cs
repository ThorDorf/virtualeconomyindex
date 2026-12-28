using System.Text.Json.Serialization;

namespace VirtualEconomyIndex.Ingestion.Connectors.Skinport;

/// <summary>
/// One element of the <c>/v1/items</c> response. Only the fields the connector stores are declared; every other
/// field of the response (including any seller or personal data) is ignored when the element is read.
/// </summary>
public sealed record SkinportItem(
    [property: JsonPropertyName("market_hash_name")] string? MarketHashName,
    [property: JsonPropertyName("version")] string? Version,
    [property: JsonPropertyName("currency")] string? Currency,
    [property: JsonPropertyName("min_price")] decimal? MinimumPrice,
    [property: JsonPropertyName("median_price")] decimal? MedianPrice,
    [property: JsonPropertyName("quantity")] int? Quantity,
    [property: JsonPropertyName("suggested_price")] decimal? SuggestedPrice,
    [property: JsonPropertyName("item_page")] string? ItemPage);
