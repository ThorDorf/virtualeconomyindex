using VirtualEconomyIndex.Web.Components.ChoiceControl;

namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>The market map: the items with the highest listed value, largest first, coloured by their change.</summary>
/// <param name="Tiles">The tiles, by descending listed value.</param>
/// <param name="Ranges">The ranges that have changes; empty while there is only one or none.</param>
/// <param name="HasChanges">False while no price is old enough to compare with; the tiles then carry the colour of their picture.</param>
public sealed record MarketMapModel(IReadOnlyList<MarketMapTile> Tiles, IReadOnlyList<ChoiceItem> Ranges, bool HasChanges)
{
    /// <summary>The short name that chooses the wording of the game.</summary>
    public string GameShortName { get; init; } = string.Empty;
}
