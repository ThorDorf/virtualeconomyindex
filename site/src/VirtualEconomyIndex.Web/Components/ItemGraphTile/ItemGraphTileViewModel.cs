namespace VirtualEconomyIndex.Web.Components.ItemGraphTile;

/// <summary>The data the tile view prints. <paramref name="LinePoints"/> and <paramref name="GroundPoints"/> are null without a graph.</summary>
public sealed record ItemGraphTileViewModel(
    string Name,
    string? Url,
    string? ImageKey,
    string Tint,
    string? PriceText,
    string? ChangeText,
    string? LinePoints,
    string? GroundPoints,
    string ViewBox,
    string? Caption,
    string? Note);
