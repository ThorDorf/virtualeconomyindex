namespace VirtualEconomyIndex.Web.Components.ChartRendering;

/// <summary>
/// An axis label. On the value axis <paramref name="PositionPercent"/> is measured from the top of the plot
/// (<c>style="top: {percent}%"</c>); on the time axis it is measured from the left (<c>style="left: {percent}%"</c>).
/// </summary>
public sealed record ChartTick(string Label, decimal PositionPercent);
