using VirtualEconomyIndex.Web.Pages.Indexes;

namespace VirtualEconomyIndex.Web.Pages.Home.Shell;

/// <summary>A game a visitor can choose, on a tile of its own colour.</summary>
/// <param name="Slug">The slug of the game.</param>
/// <param name="Name">The name of the game.</param>
/// <param name="Path">Its start page.</param>
/// <param name="ImageKey">The picture on the tile, or null.</param>
/// <param name="Set">The set of items that stands for it, or null while it has none.</param>
/// <param name="Star">Its best known item, or null while it has no price or no picture.</param>
public sealed record HomeGame(string Slug, string Name, string Path, string? ImageKey, GearSet? Set, HomeStar? Star)
{
    /// <summary>The currency of its prices; null for United States dollars.</summary>
    public string? CurrencyCode { get; init; }
}
