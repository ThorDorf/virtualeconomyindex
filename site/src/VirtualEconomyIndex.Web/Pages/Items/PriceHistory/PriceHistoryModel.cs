using VirtualEconomyIndex.Web.Components.ChartRendering;

namespace VirtualEconomyIndex.Web.Pages.Items.PriceHistory;

/// <summary>The model of <c>_PriceHistory.cshtml</c>: the parameters of <c>vc:price-chart</c>.</summary>
public sealed record PriceHistoryModel(
    string Title,
    IReadOnlyList<ChartPoint> Series,
    string Summary,
    ChartRange Range,
    IReadOnlyList<ChartRange> LockedRanges,
    string? SeriesUrl);
