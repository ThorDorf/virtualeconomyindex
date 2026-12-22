namespace VirtualEconomyIndex.Web.Components.ChartRendering;

/// <summary>
/// The close of one series on one date of the data table; <paramref name="Close"/> is null when the series has no
/// value on that date, and <paramref name="CarriedForward"/> marks a previous close carried over a day without data;
/// <paramref name="Imported"/> marks imported history.
/// </summary>
public sealed record ChartDataTableCell(decimal? Close, bool CarriedForward, bool Imported = false);
