using ChartRenderingResult = VirtualEconomyIndex.Web.Components.ChartRendering.ChartRendering;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>Several prices in one chart, each line starting at 100, so items of very different price can be compared.</summary>
/// <param name="Rendering">The lines and axis labels.</param>
/// <param name="Legend">The name and change of each line, in the order of the lines.</param>
/// <param name="Summary">The chart in one sentence, read out instead of the drawing.</param>
public sealed record ComparisonChart(ChartRenderingResult Rendering, IReadOnlyList<ComparisonChartLegendEntry> Legend, string Summary);
