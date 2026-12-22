using System.Text.Json.Serialization;

namespace VirtualEconomyIndex.Ingestion.Connectors.CsFloat;

/// <summary>One element of the price list. The price is in United States cents.</summary>
internal sealed record CsFloatPriceRow(
    [property: JsonPropertyName("market_hash_name")] string? MarketHashName,
    [property: JsonPropertyName("min_price")] long? MinimumPrice,
    [property: JsonPropertyName("quantity")] int? Quantity);
