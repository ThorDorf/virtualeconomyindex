using VirtualEconomyIndex.Web.Components.ItemGraphTile;

namespace VirtualEconomyIndex.Web.Pages.EditorialSupport.Showcase;

/// <summary>An article as a tile with its description below it.</summary>
public sealed record EditorialTile(ItemGraphTileContent Content, string Description);
