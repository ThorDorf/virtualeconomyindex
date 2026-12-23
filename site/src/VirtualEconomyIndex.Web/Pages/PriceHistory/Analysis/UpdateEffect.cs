namespace VirtualEconomyIndex.Web.Pages.PriceHistory.Analysis;

/// <summary>The change of a price around a game update, from the last week before it.</summary>
public sealed record UpdateEffect(string Name, DateOnly Day, int Week, double ChangePercent);
