using VirtualEconomyIndex.Web.Components.ItemGraphTile;

namespace VirtualEconomyIndex.Web.Components.GameTiles;

/// <summary>The heading and the tiles of <see cref="GameTilesViewComponent"/>.</summary>
public sealed record GameTilesViewModel(string Heading, IReadOnlyList<ItemGraphTileContent> Tiles);
