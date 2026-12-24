using VirtualEconomyIndex.Web.Pages.PriceHistory.Analysis;

namespace VirtualEconomyIndex.Web.Pages.PriceHistory;

/// <summary>An item on its own colour with one number, linked to its price history.</summary>
public sealed record PriceHistoryTile(string GameSlug, PriceHistoryItem Item, string Number, string? Note = null);
