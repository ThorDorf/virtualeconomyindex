namespace VirtualEconomyIndex.Web.Components.ChartRendering;

/// <summary>
/// The last-value marker (design document section 6.1): the label of the pill in the value gutter and the position
/// of the dot at the final point, as percentages of the plot from the left and from the top.
/// </summary>
public sealed record ChartLastValue(string Label, decimal LeftPercent, decimal TopPercent);
