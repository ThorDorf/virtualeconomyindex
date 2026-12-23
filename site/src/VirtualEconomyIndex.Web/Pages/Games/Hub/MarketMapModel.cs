using VirtualEconomyIndex.Web.Components.ChoiceControl;

namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>The market map: the items with the highest listed value, largest first, coloured by their change.</summary>
/// <param name="Tiles">The tiles, by descending listed value.</param>
/// <param name="Ranges">The ranges that have changes; empty while there is only one or none.</param>
/// <param name="Caption">What the size and the colour of a tile mean.</param>
/// <param name="Identifier">The start of the identifiers in the page, for a page with more than one map.</param>
/// <param name="Heading">The heading in place of the one of the game page, or null.</param>
public sealed record MarketMapModel(
    IReadOnlyList<MarketMapTile> Tiles,
    IReadOnlyList<ChoiceItem> Ranges,
    string Caption,
    string Identifier = "market-map",
    string? Heading = null);
