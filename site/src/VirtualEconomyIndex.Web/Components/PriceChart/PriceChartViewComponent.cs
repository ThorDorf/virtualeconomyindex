using System.Globalization;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.DataTable;
using VirtualEconomyIndex.Web.Components.Formatting;

namespace VirtualEconomyIndex.Web.Components.PriceChart;

/// <summary>
/// The default price chart (design document sections 4.2, 6.1 and 6.5): a plot and axes drawn on the server as SVG,
/// range links, a printed summary and a data table. It is complete without script. Locked data is never sent: the page
/// passes only the closes of an open range, and a locked range is only a link to the pricing page.
/// </summary>
public sealed class PriceChartViewComponent : ViewComponent
{
    /// <summary>The most comparison series that can be passed next to the main series (design document section 4.2).</summary>
    public const int MaximumComparisonSeries = SvgChartRenderer.MaximumSeries - 1;

    private const string CoordinateFormat = "0.0";
    private const string DateFormat = "yyyy-MM-dd";

    private readonly IStringLocalizer<PriceChartViewComponent> localizer;
    private readonly IDisplayFormatter formatter;

    public PriceChartViewComponent(IStringLocalizer<PriceChartViewComponent> localizer, IDisplayFormatter formatter)
    {
        this.localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
        this.formatter = formatter ?? throw new ArgumentNullException(nameof(formatter));
    }

    /// <summary>Builds the chart.</summary>
    /// <param name="series">The daily closes of the range. Required. Fewer than two points show the empty state.</param>
    /// <param name="title">The heading of the chart. Required.</param>
    /// <param name="summary">The generated sentence of section 6.5; the label of the plot and the printed summary. Required.</param>
    /// <param name="range">The range shown. Required; it cannot be a locked range.</param>
    /// <param name="lockedRanges">The ranges that are part of Plus: links to the pricing page.</param>
    /// <param name="omittedRanges">The ranges that get no button, because the values do not fill them.</param>
    /// <param name="seriesUrl">The JSON address the upgrade script reads, or null.</param>
    /// <param name="unit">What the values are.</param>
    /// <param name="comparisonSeries">More series, at most five; accepted and ignored until the comparison task.</param>
    /// <param name="tableOpen">Shows the data table open (binding addition, for the style guide).</param>
    /// <param name="tableOnly">Leaves the plot and the range links out, for a page whose stage already draws them.</param>
    public IViewComponentResult Invoke(
        IReadOnlyList<ChartPoint> series,
        string title,
        string summary,
        ChartRange range,
        IReadOnlyList<ChartRange>? lockedRanges = null,
        string? seriesUrl = null,
        ChartUnit unit = ChartUnit.Currency,
        IReadOnlyList<NamedSeries>? comparisonSeries = null,
        bool tableOpen = false,
        bool tableOnly = false,
        IReadOnlyList<ChartRange>? omittedRanges = null)
    {
        ArgumentNullException.ThrowIfNull(series);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentNullException.ThrowIfNull(summary);
        lockedRanges ??= [];
        comparisonSeries ??= [];
        if (comparisonSeries.Count > MaximumComparisonSeries)
        {
            throw new ArgumentException(
                $"At most {MaximumComparisonSeries} comparison series can be added; {comparisonSeries.Count} were given.",
                nameof(comparisonSeries));
        }

        var request = HttpContext.Request;
        var path = request.PathBase.Add(request.Path).Value ?? "/";
        var links = ChartRangeLinks.Build(path, request.QueryString, range, lockedRanges)
            .Where(link => omittedRanges is null || !omittedRanges.Contains(link.Range))
            .Select(link => new PriceChartRangeLinkModel(link, localizer[LabelKey(link.Range)].Value))
            .ToList();

        var named = new NamedSeries(title, SvgChartRenderer.MinimumSlot, series);
        var rendering = SvgChartRenderer.Render([named], unit, formatter);
        if (!rendering.IsEmpty)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(summary);
        }

        var model = new PriceChartViewModel(
            Title: title,
            Summary: summary,
            SeriesUrl: string.IsNullOrWhiteSpace(seriesUrl) ? null : seriesUrl,
            RangeNavigationLabel: localizer["RangeNavigationLabel"].Value,
            PlusText: localizer["Plus"].Value,
            RangeLinks: links,
            IsEmpty: rendering.IsEmpty,
            EmptyTitle: localizer["EmptyTitle"].Value,
            EmptyText: localizer["EmptyText", SvgChartRenderer.MinimumPoints.ToString(CultureInfo.InvariantCulture)].Value,
            Rendering: rendering,
            GridLinePositions: rendering.ValueTicks
                .Select(tick => (tick.PositionPercent / 100m * SvgChartRenderer.ViewBoxHeight).ToString(CoordinateFormat, CultureInfo.InvariantCulture))
                .ToList(),
            DataSummaryText: localizer["ShowDataTable"].Value,
            DataCaption: localizer[ChartDataTableBuilder.IsByWeek(series) ? "DataCaptionByWeek" : "DataCaption", title].Value,
            TableOnly: tableOnly,
            DataTableOpen: tableOpen,
            DataColumns: BuildColumns(),
            DataRows: rendering.IsEmpty ? [] : BuildRows(named, unit));

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/PriceChart/Default.cshtml", model);
    }

    private static string LabelKey(ChartRange range) => range switch
    {
        ChartRange.SevenDays => "RangeSevenDays",
        ChartRange.ThirtyDays => "RangeThirtyDays",
        ChartRange.NinetyDays => "RangeNinetyDays",
        ChartRange.OneYear => "RangeOneYear",
        ChartRange.All => "RangeAll",
        _ => throw new ArgumentOutOfRangeException(nameof(range), range, "Unknown chart range."),
    };

    private ColumnDefinition[] BuildColumns() =>
    [
        new("date", localizer["ColumnDate"].Value),
        new("close", localizer["ColumnClose"].Value, Numeric: true),
        new("source", localizer["ColumnSource"].Value),
    ];

    private List<DataTableRow> BuildRows(NamedSeries named, ChartUnit unit) =>
        ChartDataTableBuilder.Build([named])
            .Select(row =>
            {
                var cell = row.Cells[0];
                var dateTime = new TagBuilder("time");
                dateTime.Attributes["datetime"] = row.Date.ToString(DateFormat, CultureInfo.InvariantCulture);
                dateTime.InnerHtml.Append(formatter.FormatDate(new DateTimeOffset(row.Date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero)));

                IHtmlContent close = cell.Close is null
                    ? formatter.MissingValueHtml()
                    : new HtmlString(System.Net.WebUtility.HtmlEncode(FormatValue(cell.Close.Value, unit)));
                var source = localizer[cell.Imported ? "SourceImported" : cell.CarriedForward ? "SourceCarriedForward" : "SourceObserved"].Value;

                return new DataTableRow(new Dictionary<string, IHtmlContent>
                {
                    ["date"] = dateTime,
                    ["close"] = close,
                    ["source"] = new HtmlString(System.Net.WebUtility.HtmlEncode(source)),
                });
            })
            .ToList();

    private string FormatValue(decimal value, ChartUnit unit) => unit switch
    {
        ChartUnit.Currency => formatter.FormatPrice(value),
        ChartUnit.IndexPoints => formatter.FormatIndexValue(value),
        ChartUnit.Percent => formatter.FormatSharePercent(value),
        ChartUnit.PercentChange => formatter.FormatChangePercent(value),
        _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, "Unknown chart unit."),
    };
}
