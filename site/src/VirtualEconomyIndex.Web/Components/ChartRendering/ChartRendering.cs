namespace VirtualEconomyIndex.Web.Components.ChartRendering;

/// <summary>
/// Everything the chart view prints for the plot, made by <see cref="SvgChartRenderer"/>. A chart is empty when no
/// series has at least two points; it then has no path, no tick and no last value.
/// </summary>
/// <param name="Paths">One entry per drawn series, in the order the series were given.</param>
/// <param name="ValueTicks">The five value axis labels from the lowest value to the highest; the grid lines are drawn at them.</param>
/// <param name="TimeTicks">Up to five time axis labels from the earliest date to the latest.</param>
/// <param name="LastValue">The marker at the final point of the first drawn series.</param>
/// <param name="IsIndexed">True when the series were indexed to 100 at the range start, so the value axis shows index values.</param>
public sealed record ChartRendering(
    IReadOnlyList<ChartSeriesPath> Paths,
    IReadOnlyList<ChartTick> ValueTicks,
    IReadOnlyList<ChartTick> TimeTicks,
    ChartLastValue? LastValue,
    bool IsIndexed)
{
    /// <summary>The rendering of a chart with fewer than two points.</summary>
    public static ChartRendering Empty { get; } = new([], [], [], null, false);

    /// <summary>True when nothing is drawn; the view shows the empty state instead of the plot.</summary>
    public bool IsEmpty => Paths.Count == 0;
}
