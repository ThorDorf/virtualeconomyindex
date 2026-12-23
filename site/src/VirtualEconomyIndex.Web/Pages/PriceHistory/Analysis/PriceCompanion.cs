namespace VirtualEconomyIndex.Web.Pages.PriceHistory.Analysis;

/// <summary>An item that often went the same way in the same week.</summary>
public sealed record PriceCompanion(PriceHistoryItem Item, int SameDirectionPercent);
