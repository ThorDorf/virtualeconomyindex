using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Features.ImportedHistory;

namespace VirtualEconomyIndex.Web.Pages.Items.PriceHistory;

/// <summary>The model of <c>_PriceHistory.cshtml</c>: the parameters of <c>vc:price-chart</c>, and the sentence on imported days (decision DATA-3).</summary>
public sealed record PriceHistoryModel(
    string Title,
    IReadOnlyList<ChartPoint> Series,
    string Summary,
    ChartRange Range,
    IReadOnlyList<ChartRange> LockedRanges,
    string? SeriesUrl,
    string? ImportedText = null,
    ImportedHistoryCredit? ImportedCredit = null);
