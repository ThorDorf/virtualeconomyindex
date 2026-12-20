using System.Text.Json;

using VirtualEconomyIndex.Ingestion.History.Contract;

namespace VirtualEconomyIndex.Ingestion.History.SkinportSalesHistory;

/// <summary>The statistics of one response and the number of rows that were skipped.</summary>
public sealed record SkinportSalesHistoryParseResult(IReadOnlyList<SourceWindowStatistic> Statistics, int SkippedRowCount);

/// <summary>
/// Turns the <c>/v1/sales/history</c> array into window statistics. Pure: no network, no conversion. The windows
/// <c>last_24_hours</c>, <c>last_7_days</c>, <c>last_30_days</c> and <c>last_90_days</c> become 1, 7, 30 and 90 days;
/// a window with volume 0 is skipped. When several rows share a name (variants), the row with the larger volume
/// is kept for each window, so the result has at most one statistic per name and window.
/// </summary>
public static class SkinportSalesHistoryResponseParser
{
    public static async Task<SkinportSalesHistoryParseResult> ParseAsync(Stream responseStream, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(responseStream);

        Dictionary<(string Name, short Window), SourceWindowStatistic> byKey = [];
        List<(string Name, short Window)> order = [];
        int skippedRowCount = 0;

        await foreach (JsonElement element in JsonSerializer.DeserializeAsyncEnumerable<JsonElement>(responseStream, cancellationToken: cancellationToken))
        {
            SkinportSalesHistoryItem? item = null;
            if (element.ValueKind == JsonValueKind.Object)
            {
                try
                {
                    item = element.Deserialize<SkinportSalesHistoryItem>();
                }
                catch (JsonException)
                {
                    item = null;
                }
            }

            if (item is null || string.IsNullOrEmpty(item.MarketHashName) || string.IsNullOrEmpty(item.Currency))
            {
                skippedRowCount++;
                continue;
            }

            Add(item, item.Last24Hours, 1);
            Add(item, item.Last7Days, 7);
            Add(item, item.Last30Days, 30);
            Add(item, item.Last90Days, 90);
        }

        return new SkinportSalesHistoryParseResult([.. order.Select(key => byKey[key])], skippedRowCount);

        void Add(SkinportSalesHistoryItem item, SkinportSalesHistoryWindow? window, short days)
        {
            if (window is not { Volume: > 0 })
            {
                return;
            }

            SourceWindowStatistic statistic = new(
                item.MarketHashName!,
                days,
                window.Minimum,
                window.Maximum,
                window.Average,
                window.Median,
                window.Volume.Value,
                item.Currency!);
            (string, short) key = (statistic.MarketHashName, days);
            if (!byKey.TryGetValue(key, out SourceWindowStatistic? existing))
            {
                order.Add(key);
                byKey[key] = statistic;
            }
            else if (statistic.Volume > existing.Volume)
            {
                byKey[key] = statistic;
            }
        }
    }
}
