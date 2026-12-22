using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.PriceChart;
using VirtualEconomyIndex.Web.Features.PublicData.ChartSeries;

namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>
/// Reads the daily values of an index for a chart. The window is the one of the chart series endpoint, so the drawn chart
/// and its script upgrade show the same days. Used by the game hub and by the index page.
/// </summary>
public sealed class IndexChartDataFactory(
    IIndexValuesQuery indexValuesQuery,
    ChartSummaryBuilder summaryBuilder,
    IDisplayFormatter formatter,
    IStringLocalizer<IndexChartDataFactory> text,
    TimeProvider timeProvider)
{
    /// <summary>The ranges that are part of Plus (decision MON-1): shown as links to the pricing page, never as data.</summary>
    public static IReadOnlyList<ChartRange> LockedRanges { get; } = [ChartRange.OneYear, ChartRange.All];

    public async Task<IndexChartData> CreateAsync(
        short indexIdentifier,
        string indexSlug,
        string indexName,
        ChartRange range,
        ChartUnit unit,
        CancellationToken cancellationToken)
    {
        var rangeValue = ChartRangeLinks.Value(range);
        if (!ChartSeriesRange.TryGetDays(rangeValue, out var days))
        {
            throw new ArgumentOutOfRangeException(nameof(range), range, "Only the free ranges have data.");
        }

        var window = ChartSeriesWindow.Create(timeProvider.GetUtcNow().UtcDateTime, days);
        var values = await indexValuesQuery.GetAsync(indexIdentifier, window.FromUtc, window.ToUtc, IndexValueGranularity.Daily, cancellationToken);
        var points = (values?.Values ?? [])
            .Select(value => new ChartPoint(DateOnly.FromDateTime(value.PeriodStartUtc), value.Value))
            .ToList();
        var summary = points.Count < SvgChartRenderer.MinimumPoints
            ? string.Empty
            : summaryBuilder.Build(indexName, points, unit, range, text["Source"].Value, formatter);

        return new IndexChartData(points, range, summary, $"/data/chart-series/indexes/{indexSlug}.json?range={rangeValue}");
    }
}
