using System.Text.Json;
using System.Text.Json.Serialization;

namespace VirtualEconomyIndex.Ingestion.Connectors.DMarket;

/// <summary>The body of a <c>POST /marketplace-api/v1/aggregated-prices</c> request.</summary>
internal sealed record DMarketPriceRequest(
    [property: JsonPropertyName("filter")] DMarketPriceFilter Filter,
    [property: JsonPropertyName("limit")] string Limit);

internal sealed record DMarketPriceFilter(
    [property: JsonPropertyName("game")] string Game,
    [property: JsonPropertyName("titles")] IReadOnlyList<string> Titles);

/// <summary>The response; each element is read on its own, so one malformed row does not lose the others.</summary>
internal sealed record DMarketPriceResponse(
    [property: JsonPropertyName("aggregatedPrices")] IReadOnlyList<JsonElement>? AggregatedPrices);

/// <summary>The best offer and the best order of one title. Counts are integers written as text.</summary>
internal sealed record DMarketPriceRow(
    [property: JsonPropertyName("title")] string? Title,
    [property: JsonPropertyName("offerBestPrice")] DMarketAmount? OfferBestPrice,
    [property: JsonPropertyName("offerCount")] string? OfferCount,
    [property: JsonPropertyName("orderBestPrice")] DMarketAmount? OrderBestPrice);

/// <summary>An amount in the smallest unit of its currency, written as text: <c>1234</c> with <c>USD</c> is $12.34.</summary>
internal sealed record DMarketAmount(
    [property: JsonPropertyName("Currency")] string? Currency,
    [property: JsonPropertyName("Amount")] string? Amount);
