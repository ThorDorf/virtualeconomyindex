using VirtualEconomyIndex.Web.Components.ItemGraphTile;

namespace VirtualEconomyIndex.Web.Pages.Account.Watchlist;

/// <summary>One item of the list below the stage.</summary>
/// <param name="Path">The watched address.</param>
/// <param name="AliasPath">The other address of the same thing, or null.</param>
/// <param name="Name">The name with the version, for the star.</param>
/// <param name="Tile">The picture, the price and the line.</param>
/// <param name="VersionLabel">The version, or null when the item has only one.</param>
/// <param name="ChangeText">The change over 24 hours, or null when it is unknown or rounds to nothing.</param>
/// <param name="SinceLabel">The words before <paramref name="SinceText"/>, such as "Since 3 Dec".</param>
/// <param name="SinceText">The change since the item was added, or null.</param>
/// <param name="Quantity">How many the visitor has, or null for an item that is only followed.</param>
/// <param name="ValueText">What they are worth together, or null for one piece and without a price.</param>
public sealed record WatchlistTile(
    string Path,
    string? AliasPath,
    string Name,
    ItemGraphTileContent Tile,
    string? VersionLabel,
    string? ChangeText,
    string SinceLabel,
    string? SinceText,
    decimal? Quantity = null,
    string? ValueText = null);
