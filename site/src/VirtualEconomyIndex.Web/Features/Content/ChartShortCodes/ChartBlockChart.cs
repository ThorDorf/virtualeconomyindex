using VirtualEconomyIndex.Web.Components.ChartRendering;

namespace VirtualEconomyIndex.Web.Features.Content.ChartShortCodes;

/// <summary>One range of a chart inside an editorial page.</summary>
/// <param name="Title">The heading of the chart.</param>
/// <param name="Summary">The summary sentence, empty when there are too few points for a chart.</param>
/// <param name="Series">The daily values, oldest first.</param>
/// <param name="Unit">What the values are.</param>
/// <param name="Range">The range shown.</param>
/// <param name="OmittedRanges">The ranges without a button, because the values do not fill them or are not free.</param>
/// <param name="SeriesUrl">The JSON address of the same series, or null when there is none.</param>
/// <param name="SourceNote">Source and last observation date, or null when nothing was observed.</param>
/// <param name="Index">The footer of an index chart; null for a price chart.</param>
public sealed record ChartBlockChart(
    string Title,
    string Summary,
    IReadOnlyList<ChartPoint> Series,
    ChartUnit Unit,
    ChartRange Range,
    IReadOnlyList<ChartRange> OmittedRanges,
    string? SeriesUrl,
    string? SourceNote,
    ChartBlockIndexFooter? Index);
