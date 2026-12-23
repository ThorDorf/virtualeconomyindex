namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>One line of the chart in its legend.</summary>
/// <param name="Slot">The colour of the line, 1 to 6.</param>
/// <param name="Name">The item.</param>
/// <param name="ChangeText">The change over the year.</param>
public sealed record ComparisonChartLegendEntry(int Slot, string Name, string ChangeText);
