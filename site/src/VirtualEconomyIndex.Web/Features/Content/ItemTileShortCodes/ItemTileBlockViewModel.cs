using VirtualEconomyIndex.Web.Components.ItemGraphTile;
using VirtualEconomyIndex.Web.Components.TradingCardBinder;

namespace VirtualEconomyIndex.Web.Features.Content.ItemTileShortCodes;

/// <summary>The items of one block and the sentence below them.</summary>
/// <param name="Tiles">The items as tiles.</param>
/// <param name="Cards">The same items as drawn cards, or empty when one of them is no trading card. Shown instead of the tiles.</param>
/// <param name="Note">What the price and the graph are.</param>
public sealed record ItemTileBlockViewModel(IReadOnlyList<ItemGraphTileContent> Tiles, IReadOnlyList<TradingCardPocket> Cards, string Note);
