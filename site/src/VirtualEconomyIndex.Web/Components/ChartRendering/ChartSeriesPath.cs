namespace VirtualEconomyIndex.Web.Components.ChartRendering;

/// <summary>
/// The SVG path data of one series in the <c>viewBox</c> 0 0 1000 300: the line, and the area closed to the bottom
/// edge, which exists only when exactly one series is drawn (design document sections 6.1 and 6.4).
/// </summary>
public sealed record ChartSeriesPath(string LinePath, string? AreaPath, int Slot);
