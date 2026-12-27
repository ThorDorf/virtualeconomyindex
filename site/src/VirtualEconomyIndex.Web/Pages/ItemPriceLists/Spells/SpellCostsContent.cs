using VirtualEconomyIndex.Web.Components.ChartRendering;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.Spells;

/// <summary>What the section with the cost of an hour of casting prints.</summary>
/// <param name="Rows">The spells; the first ones, as many as there are lines, have a large number too.</param>
/// <param name="Lines">The cost of an hour in each month.</param>
/// <param name="ValueTicks">The amounts beside the graph.</param>
/// <param name="YearTicks">The years below it.</param>
/// <param name="YearAgoMark">The point of the first line a year ago.</param>
/// <param name="Month">The last month, such as "December 2026".</param>
/// <param name="YearAgoMonth">The same month a year earlier.</param>
/// <param name="CastsPerHour">The casts that are counted.</param>
/// <param name="SourceUrl">The page of the source of the prices.</param>
public sealed record SpellCostsContent(
    IReadOnlyList<SpellCostRow> Rows,
    IReadOnlyList<ChartSeriesPath> Lines,
    IReadOnlyList<ChartTick> ValueTicks,
    IReadOnlyList<ChartTick> YearTicks,
    SpellCostMark YearAgoMark,
    string Month,
    string YearAgoMonth,
    int CastsPerHour,
    string SourceUrl);
