namespace VirtualEconomyIndex.Web.Components.ChartRendering;

/// <summary>
/// An axis label. On the value axis <paramref name="PositionPercent"/> is measured from the top of the plot
/// (<c>y="{percent}%"</c>); on the time axis it is measured from the left (<c>x="{percent}%"</c>).
/// </summary>
public sealed record ChartTick(string Label, decimal PositionPercent);
