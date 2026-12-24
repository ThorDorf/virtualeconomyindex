namespace VirtualEconomyIndex.Web.Components.ChartRendering;

/// <summary>One line of the chart in its legend.</summary>
/// <param name="Slot">The colour of the line, 1 to 6.</param>
/// <param name="Name">The item.</param>
/// <param name="ChangeText">The change over the period.</param>
/// <param name="Values">The value of every day, separated by spaces, or null.</param>
/// <param name="Url">The page of the item, or null.</param>
public sealed record ComparisonChartLegendEntry(int Slot, string Name, string ChangeText, string? Values = null, string? Url = null);
