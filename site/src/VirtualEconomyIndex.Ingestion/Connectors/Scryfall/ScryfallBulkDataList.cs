using System.Text.Json.Serialization;

namespace VirtualEconomyIndex.Ingestion.Connectors.Scryfall;

/// <summary>The response of <c>GET /bulk-data</c>: the list of bulk files.</summary>
public sealed record ScryfallBulkDataList(
    [property: JsonPropertyName("data")] IReadOnlyList<ScryfallBulkDataEntry>? Data);

/// <summary>One bulk file of the listing, with the fields of the gzip-compressed JSON Lines format the connector reads.</summary>
public sealed record ScryfallBulkDataEntry(
    [property: JsonPropertyName("type")] string? Type,
    [property: JsonPropertyName("updated_at")] string? UpdatedAt,
    [property: JsonPropertyName("jsonl_download_uri")] string? JsonLinesDownloadUri,
    [property: JsonPropertyName("compressed_size")] long? CompressedSize);
