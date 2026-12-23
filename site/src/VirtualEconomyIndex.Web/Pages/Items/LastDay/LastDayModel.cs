using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Components.StageGraph;

namespace VirtualEconomyIndex.Web.Pages.Items.LastDay;

/// <summary>The model of <c>_LastDay.cshtml</c>.</summary>
/// <param name="Hours">The price of each hour; the last one is the current price.</param>
/// <param name="ChangePercent">The change from the first to the last of them.</param>
/// <param name="TradedText">How many were traded in the 24 hours, or null when that is not known.</param>
/// <param name="Times">The times below the graph.</param>
/// <param name="Tint">The background colour of the item.</param>
/// <param name="Format">How the script prints a price.</param>
public sealed record LastDayModel(HourlyPrices Hours, decimal ChangePercent, string? TradedText, IReadOnlyList<LastDayTime> Times, string Tint, StageNumberFormat Format);

/// <summary>A time below the graph, and how far from its left edge it stands.</summary>
public sealed record LastDayTime(string Text, string Left);
