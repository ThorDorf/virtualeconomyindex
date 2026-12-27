namespace VirtualEconomyIndex.Web.Pages.Games.Markets;

/// <summary>One item of the home page with its price at every marketplace, the lowest first.</summary>
/// <param name="Item">The item.</param>
/// <param name="Steps">The marketplaces and their prices.</param>
/// <param name="MarketsPath">The page with every gap of its game.</param>
public sealed record HomeLadder(MarketGap Item, IReadOnlyList<(string Marketplace, string Price)> Steps, string MarketsPath);
