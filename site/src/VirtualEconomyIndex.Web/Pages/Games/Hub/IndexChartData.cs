using VirtualEconomyIndex.Web.Components.ChartRendering;

namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>The series of one index over one range, ready for a chart component.</summary>
/// <param name="Points">The daily values, ascending by date.</param>
/// <param name="Range">The range they cover.</param>
/// <param name="Summary">The summary sentence, empty when there are too few points for a chart.</param>
/// <param name="SeriesUrl">The JSON address of the same series (task WEB-014).</param>
public sealed record IndexChartData(IReadOnlyList<ChartPoint> Points, ChartRange Range, string Summary, string SeriesUrl);
