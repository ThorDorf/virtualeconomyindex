using VirtualEconomyIndex.Web.Components.ItemGraphTile;

namespace VirtualEconomyIndex.Web.Features.Content.ItemTileShortCodes;

/// <summary>The tiles of one block and the sentence below them.</summary>
public sealed record ItemTileBlockViewModel(IReadOnlyList<ItemGraphTileContent> Tiles, string Note);
