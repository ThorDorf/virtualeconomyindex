using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Features.ImportedHistory;

namespace VirtualEconomyIndex.Web.Pages.Items.PriceHistory;

/// <summary>
/// The model of <c>_PriceHistory.cshtml</c>: the parameters of <c>vc:price-chart</c>, and the sentence on imported days (decision DATA-3).
/// <c>Months</c> is how far back the prices reach, whatever range is shown; <c>Offered</c> are the ranges they fill.
/// <c>LastDay</c> is set when the last 24 hours are shown.
/// </summary>
public sealed record PriceHistoryModel(
    string Title,
    IReadOnlyList<ChartPoint> Series,
    string Summary,
    ChartRange Range,
    int Months,
    IReadOnlyList<OfferedRange> Offered,
    string? ImportedText = null,
    ImportedHistoryCredit? ImportedCredit = null,
    LastDayPrices? LastDay = null);
