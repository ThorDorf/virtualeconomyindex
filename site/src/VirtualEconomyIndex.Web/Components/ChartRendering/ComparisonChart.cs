namespace VirtualEconomyIndex.Web.Components.ChartRendering;

/// <summary>Several prices in one chart, each line starting at the same height, so items of very different price can be compared.</summary>
/// <param name="Rendering">The lines and axis labels.</param>
/// <param name="Legend">The name and change of each line, in the order of the lines.</param>
/// <param name="Summary">The chart in one sentence, read out instead of the drawing.</param>
/// <param name="FirstDay">The first day of every line when the legend holds their values, so that a script can show the values of a day; otherwise null.</param>
/// <param name="PeriodText">The period of the chart beside the legend, or null.</param>
public sealed record ComparisonChart(
    ChartRendering Rendering,
    IReadOnlyList<ComparisonChartLegendEntry> Legend,
    string Summary,
    DateOnly? FirstDay = null,
    string? PeriodText = null);
