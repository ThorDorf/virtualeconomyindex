using VirtualEconomyIndex.Web.Components.TradingCard;

namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>What the tile of a category shows in a game with drawn cards: its most valuable cards, none for sealed products, and its highest price in words.</summary>
public sealed record GameHubCategoryFan(IReadOnlyList<TradingCardContent> Cards, string TopPriceText);
