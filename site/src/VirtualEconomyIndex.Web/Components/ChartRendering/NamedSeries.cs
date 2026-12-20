namespace VirtualEconomyIndex.Web.Components.ChartRendering;

/// <summary>
/// A chart series with the name shown in the legend and the data table, and its fixed colour slot from 1 to 6
/// (design document section 6.4: the slot follows the marketplace, never its rank).
/// </summary>
public sealed record NamedSeries(string Name, int Slot, IReadOnlyList<ChartPoint> Points);
