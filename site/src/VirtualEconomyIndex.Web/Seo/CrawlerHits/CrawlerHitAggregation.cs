using VirtualEconomyIndex.Data.Writers;

namespace VirtualEconomyIndex.Web.Seo.CrawlerHits;

/// <summary>
/// Pure arithmetic of a flush: aggregates per <c>(hit_date, crawler_name, page_type, status_code)</c> with request count,
/// bytes, median and nearest-rank 95th percentile of the response times (architecture section 9.7, item 2 (d)), and the
/// merge of aggregates kept after a failed write.
/// </summary>
public static class CrawlerHitAggregation
{
    private const double Percentile95 = 0.95;

    /// <summary>Aggregates the entries; the page type of each path comes from <paramref name="pageTypeOfPath"/>.</summary>
    public static IReadOnlyList<CrawlerHitAggregate> Aggregate(IEnumerable<CrawlerHitEntry> entries, Func<string, string> pageTypeOfPath)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(pageTypeOfPath);

        return entries
            .GroupBy(entry => (
                HitDate: DateOnly.FromDateTime(entry.RequestedAtUtc),
                entry.CrawlerName,
                PageType: pageTypeOfPath(entry.Path),
                entry.StatusCode))
            .OrderBy(group => group.Key.HitDate)
            .ThenBy(group => group.Key.CrawlerName, StringComparer.Ordinal)
            .ThenBy(group => group.Key.PageType, StringComparer.Ordinal)
            .ThenBy(group => group.Key.StatusCode)
            .Select(group =>
            {
                var milliseconds = group.Select(entry => entry.ElapsedMilliseconds).ToList();
                return new CrawlerHitAggregate(
                    group.Key.HitDate,
                    group.Key.CrawlerName,
                    group.Key.PageType,
                    (short)group.Key.StatusCode,
                    milliseconds.Count,
                    Median(milliseconds),
                    NearestRankPercentile95(milliseconds),
                    group.Sum(entry => entry.ResponseBytes));
            })
            .ToList();
    }

    /// <summary>The median; for an even count the mean of the two middle values, rounded half away from zero.</summary>
    public static int Median(IReadOnlyCollection<int> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (values.Count == 0)
        {
            throw new ArgumentException("At least one value is needed.", nameof(values));
        }

        var sorted = values.Order().ToArray();
        var middle = sorted.Length / 2;
        return sorted.Length % 2 == 1
            ? sorted[middle]
            : (int)Math.Round(((long)sorted[middle - 1] + sorted[middle]) / 2.0, MidpointRounding.AwayFromZero);
    }

    /// <summary>The 95th percentile by nearest rank: the value at rank ceiling(0.95 × count) of the sorted values.</summary>
    public static int NearestRankPercentile95(IReadOnlyCollection<int> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (values.Count == 0)
        {
            throw new ArgumentException("At least one value is needed.", nameof(values));
        }

        var sorted = values.Order().ToArray();
        var rank = (int)Math.Ceiling(Math.Round(Percentile95 * sorted.Length, 9));
        return sorted[Math.Clamp(rank, 1, sorted.Length) - 1];
    }

    /// <summary>
    /// Merges aggregates with the same key: counts and bytes are added, the median becomes the request-weighted mean of the
    /// medians (rounded half away from zero) and the 95th percentile the larger one.
    /// </summary>
    public static IReadOnlyList<CrawlerHitAggregate> Merge(IEnumerable<CrawlerHitAggregate> aggregates)
    {
        ArgumentNullException.ThrowIfNull(aggregates);

        return aggregates
            .GroupBy(aggregate => (aggregate.HitDate, aggregate.CrawlerName, aggregate.PageType, aggregate.StatusCode))
            .OrderBy(group => group.Key.HitDate)
            .ThenBy(group => group.Key.CrawlerName, StringComparer.Ordinal)
            .ThenBy(group => group.Key.PageType, StringComparer.Ordinal)
            .ThenBy(group => group.Key.StatusCode)
            .Select(group =>
            {
                var requestCount = group.Sum(aggregate => (long)aggregate.RequestCount);
                var weightedMedian = requestCount == 0
                    ? 0
                    : group.Sum(aggregate => (double)aggregate.MedianResponseMilliseconds * aggregate.RequestCount) / requestCount;
                return new CrawlerHitAggregate(
                    group.Key.HitDate,
                    group.Key.CrawlerName,
                    group.Key.PageType,
                    group.Key.StatusCode,
                    (int)Math.Min(requestCount, int.MaxValue),
                    (int)Math.Round(weightedMedian, MidpointRounding.AwayFromZero),
                    group.Max(aggregate => aggregate.Percentile95ResponseMilliseconds),
                    group.Sum(aggregate => aggregate.ResponseBytes));
            })
            .ToList();
    }
}
