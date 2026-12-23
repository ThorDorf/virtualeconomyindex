namespace VirtualEconomyIndex.Web.Components.ColourWall;

/// <summary>What a colour wall shows.</summary>
/// <param name="Heading">The heading above the swatches.</param>
/// <param name="Tiles">The swatches in any order; the wall orders them by colour.</param>
/// <param name="Lead">One sentence below the heading, or null.</param>
/// <param name="AllItemsText">The text of the link to the whole list, or null for none.</param>
/// <param name="AllItemsUrl">Where that link leads.</param>
public sealed record ColourWallContent(
    string Heading, IReadOnlyList<ColourWallTile> Tiles, string? Lead = null, string? AllItemsText = null, string? AllItemsUrl = null);
