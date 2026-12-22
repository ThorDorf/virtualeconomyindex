using VirtualEconomyIndex.Web.Components.ChartRendering;

namespace VirtualEconomyIndex.Web.Components.IndexChart;

/// <summary>
/// The values the IndexChart markup is written from. Everything above the footer is passed unchanged to
/// <c>PriceChart</c>, which owns all chart markup; the footer holds the base statement and two links.
/// </summary>
public sealed record IndexChartViewModel(
    IReadOnlyList<ChartPoint> Series,
    string Title,
    string Summary,
    ChartRange Range,
    IReadOnlyList<ChartRange> LockedRanges,
    string? SeriesUrl,
    IReadOnlyList<NamedSeries> ComparisonSeries,
    bool TableOpen,
    string BaseStatement,
    string ConstituentsUrl,
    string ConstituentsText,
    string MethodologyUrl,
    string MethodologyText);
