using VirtualEconomyIndex.Web.Components.TradingCard;

namespace VirtualEconomyIndex.Web.Pages.ItemLists.List;

/// <summary>Another list of the same game, shown by its most valuable item.</summary>
/// <param name="Name">The name of the category.</param>
/// <param name="Path">The page of the list.</param>
/// <param name="TopPriceText">The price of its most valuable item, such as "Up to $1,696.21".</param>
/// <param name="Hue">The background colour of the tile.</param>
/// <param name="ImageKey">The picture of an item, or null when the tile shows cards.</param>
/// <param name="Cards">The most valuable trading cards, or empty when the tile shows a picture.</param>
public sealed record ItemListNeighbour(string Name, string Path, string TopPriceText, int? Hue, string? ImageKey, IReadOnlyList<TradingCardContent> Cards);
