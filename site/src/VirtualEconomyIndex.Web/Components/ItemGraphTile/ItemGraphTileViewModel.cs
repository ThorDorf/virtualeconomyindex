namespace VirtualEconomyIndex.Web.Components.ItemGraphTile;

/// <summary>The data the tile view prints. <paramref name="LinePoints"/> and <paramref name="GroundPoints"/> are null without a graph.</summary>
public sealed record ItemGraphTileViewModel(
    string Name,
    string Url,
    string? ImageKey,
    string Tint,
    string? PriceText,
    string? ChangeText,
    string? LinePoints,
    string? GroundPoints,
    string ViewBox,
    string? Caption,
    string? Note)
{
    private const int LongPriceLength = 11;

    /// <summary>Whether the price is one of many digits, such as "149,999,997 gp", which needs smaller figures in a narrow tile.</summary>
    public bool IsPriceLong => PriceText?.Length > LongPriceLength;
}
