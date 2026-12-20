using System.Text.Json.Serialization;

namespace VirtualEconomyIndex.Ingestion.Connectors.Scryfall;

/// <summary>The fields of one card object of the <c>default_cards</c> file that the connector reads; everything else is ignored.</summary>
public sealed record ScryfallCardLine(
    [property: JsonPropertyName("id")] string? Identifier,
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("set")] string? SetCode,
    [property: JsonPropertyName("collector_number")] string? CollectorNumber,
    [property: JsonPropertyName("lang")] string? Language,
    [property: JsonPropertyName("layout")] string? Layout,
    [property: JsonPropertyName("games")] IReadOnlyList<string>? Games,
    [property: JsonPropertyName("finishes")] IReadOnlyList<string>? Finishes,
    [property: JsonPropertyName("prices")] ScryfallCardPrices? Prices);

/// <summary>The price object of a card; only the United States dollar price of the non-foil finish is read.</summary>
public sealed record ScryfallCardPrices(
    [property: JsonPropertyName("usd")] string? UnitedStatesDollars);
