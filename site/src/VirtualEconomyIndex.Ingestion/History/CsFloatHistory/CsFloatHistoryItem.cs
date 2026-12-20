using System.Text.Json.Serialization;

namespace VirtualEconomyIndex.Ingestion.History.CsFloatHistory;

/// <summary>One element of the CSFloat history graph array. <c>avg_price</c> is in United States cents (ING-064 step 1).</summary>
public sealed record CsFloatHistoryItem(
    [property: JsonPropertyName("day")] string? Day,
    [property: JsonPropertyName("count")] int? Count,
    [property: JsonPropertyName("avg_price")] decimal? AveragePriceCents);
