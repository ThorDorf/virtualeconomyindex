using System.Globalization;
using System.Text.Json;
using VirtualEconomyIndex.Ingestion.History.Contract;

namespace VirtualEconomyIndex.Ingestion.History.CsFloatHistory;

/// <summary>
/// Turns the history graph array into daily points. Pure: no network. Each element becomes one
/// <c>AverageSale</c> point in United States dollars: <c>avg_price</c> is divided by 100 because it is in cents.
/// A row without a readable day, without a non-negative price, or repeating a day already read is skipped and counted.
/// </summary>
public static class CsFloatHistoryResponseParser
{
    /// <summary>The price kind written for every point (ING-064 step 1).</summary>
    public const string PriceKindAverageSale = "AverageSale";

    /// <summary>The currency of every point after the division by 100.</summary>
    public const string CurrencyCodeUsDollar = "USD";

    private const decimal CentsPerDollar = 100m;

    public static async Task<CsFloatHistoryParseResult> ParseAsync(Stream responseStream, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(responseStream);

        List<SourceDailyPoint> points = [];
        HashSet<DateOnly> seenDays = [];
        int skippedRowCount = 0;

        await foreach (JsonElement element in JsonSerializer.DeserializeAsyncEnumerable<JsonElement>(responseStream, cancellationToken: cancellationToken))
        {
            CsFloatHistoryItem? item = null;
            if (element.ValueKind == JsonValueKind.Object)
            {
                try
                {
                    item = element.Deserialize<CsFloatHistoryItem>();
                }
                catch (JsonException)
                {
                    item = null;
                }
            }

            DateOnly? day = item is null ? null : ParseDay(item.Day);
            if (item is null || day is null || item.AveragePriceCents is null || item.AveragePriceCents < 0m || !seenDays.Add(day.Value))
            {
                skippedRowCount++;
                continue;
            }

            points.Add(new SourceDailyPoint(
                day.Value,
                PriceKindAverageSale,
                item.AveragePriceCents.Value / CentsPerDollar,
                CurrencyCodeUsDollar,
                item.Count is >= 0 ? item.Count : null));
        }

        return new CsFloatHistoryParseResult(points, skippedRowCount);
    }

    private static DateOnly? ParseDay(string? text)
    {
        if (string.IsNullOrWhiteSpace(text) || !DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset value))
        {
            return null;
        }

        return DateOnly.FromDateTime(value.UtcDateTime);
    }
}
