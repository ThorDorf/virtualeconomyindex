namespace VirtualEconomyIndex.Web.Components.ChartRendering;

/// <summary>One date of the chart data table with one cell per series, in the order the series were given.</summary>
public sealed record ChartDataTableRow(DateOnly Date, IReadOnlyList<ChartDataTableCell> Cells);
