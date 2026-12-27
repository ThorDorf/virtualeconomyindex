namespace VirtualEconomyIndex.Web.Components.StageGraph;

/// <summary>One price for every hour, oldest first, without a gap.</summary>
/// <param name="FirstHourUtc">The hour of the first price.</param>
/// <param name="Prices">The prices.</param>
public sealed record HourlyPrices(DateTime FirstHourUtc, IReadOnlyList<decimal> Prices);
