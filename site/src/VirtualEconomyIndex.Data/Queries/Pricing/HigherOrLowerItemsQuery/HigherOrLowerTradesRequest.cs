#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>Which items are traded often enough that players know them. The day of the prices itself does not count, so a round does not change during its day.</summary>
/// <param name="SourceNames">The sources of <c>source_price_daily</c> that carry the trades of the game.</param>
/// <param name="DayCount">The number of days before the day of the prices whose trades are added up.</param>
/// <param name="MinimumTradesPerDay">The lowest average number of units traded a day.</param>
public sealed record HigherOrLowerTradesRequest(IReadOnlyList<string> SourceNames, int DayCount, int MinimumTradesPerDay);
