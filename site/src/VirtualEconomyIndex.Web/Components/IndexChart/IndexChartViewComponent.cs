using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Components.ChartRendering;

namespace VirtualEconomyIndex.Web.Components.IndexChart;

/// <summary>
/// The chart of an index (design document section 4.2): the PriceChart in index points, plus a footer line with the
/// base statement and the links to the constituents and the methodology.
/// </summary>
public sealed class IndexChartViewComponent : ViewComponent
{
    private readonly IStringLocalizer<IndexChartViewComponent> localizer;

    public IndexChartViewComponent(IStringLocalizer<IndexChartViewComponent> localizer)
    {
        this.localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
    }

    /// <summary>Builds the chart.</summary>
    /// <param name="series">The daily closes of the range. Required. Fewer than two points show the empty state.</param>
    /// <param name="title">The heading of the chart. Required.</param>
    /// <param name="summary">The generated sentence of section 6.5. Required.</param>
    /// <param name="range">The range shown. Required; it cannot be a locked range.</param>
    /// <param name="constituentsUrl">The target of the "Constituents" link. Required.</param>
    /// <param name="methodologyUrl">The target of the "Methodology" link. Required.</param>
    /// <param name="baseStatement">The base of the index as a sentence, printed as supplied. Required.</param>
    /// <param name="lockedRanges">The ranges that are part of Plus: links to the pricing page.</param>
    /// <param name="seriesUrl">The JSON address the upgrade script reads, or null.</param>
    /// <param name="comparisonSeries">More series, at most five.</param>
    /// <param name="tableOpen">Shows the data table open.</param>
    public IViewComponentResult Invoke(
        IReadOnlyList<ChartPoint> series,
        string title,
        string summary,
        ChartRange range,
        string constituentsUrl,
        string methodologyUrl,
        string baseStatement,
        IReadOnlyList<ChartRange>? lockedRanges = null,
        string? seriesUrl = null,
        IReadOnlyList<NamedSeries>? comparisonSeries = null,
        bool tableOpen = false)
    {
        ArgumentNullException.ThrowIfNull(series);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentNullException.ThrowIfNull(summary);
        ArgumentException.ThrowIfNullOrWhiteSpace(constituentsUrl);
        ArgumentException.ThrowIfNullOrWhiteSpace(methodologyUrl);
        ArgumentException.ThrowIfNullOrWhiteSpace(baseStatement);

        var model = new IndexChartViewModel(
            Series: series,
            Title: title,
            Summary: summary,
            Range: range,
            LockedRanges: lockedRanges ?? [],
            SeriesUrl: seriesUrl,
            ComparisonSeries: comparisonSeries ?? [],
            TableOpen: tableOpen,
            BaseStatement: baseStatement,
            ConstituentsUrl: constituentsUrl,
            ConstituentsText: localizer["Constituents"].Value,
            MethodologyUrl: methodologyUrl,
            MethodologyText: localizer["Methodology"].Value);

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/IndexChart/Default.cshtml", model);
    }
}
