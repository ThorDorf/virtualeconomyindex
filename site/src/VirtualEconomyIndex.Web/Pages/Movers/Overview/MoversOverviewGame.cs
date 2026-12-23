using VirtualEconomyIndex.Web.Components.ItemGrid;
using VirtualEconomyIndex.Web.Pages.Games.Hub;

namespace VirtualEconomyIndex.Web.Pages.Movers.Overview;

/// <summary>The rows of one game on <c>/movers/</c>.</summary>
/// <param name="Slug">The slug of the game.</param>
/// <param name="Name">The full name of the game.</param>
/// <param name="Gainers">The cards of the largest rises.</param>
/// <param name="Losers">The cards of the largest falls.</param>
/// <param name="Wall">The wall of tiles, or null for a game with too few moves to fill one: then the cards are shown.</param>
/// <param name="IsWeek">Whether the moves are those of 7 days, because no item moved in 24 hours.</param>
/// <param name="Links">The ways into the game: its full lists while they are served, and its hub.</param>
public sealed record MoversOverviewGame(
    string Slug,
    string Name,
    IReadOnlyList<ItemGridEntry> Gainers,
    IReadOnlyList<ItemGridEntry> Losers,
    MarketMapModel? Wall,
    bool IsWeek,
    IReadOnlyList<MoversOverviewLink> Links)
{
    public const string SectionPrefix = "movers-";

    /// <summary>The identifier of the section of the game.</summary>
    public string SectionIdentifier => SectionPrefix + Slug;
}
