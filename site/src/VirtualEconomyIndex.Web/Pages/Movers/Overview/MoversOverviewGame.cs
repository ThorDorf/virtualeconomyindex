using VirtualEconomyIndex.Web.Components.ItemGrid;

namespace VirtualEconomyIndex.Web.Pages.Movers.Overview;

/// <summary>The rows of one game on <c>/movers/</c>.</summary>
/// <param name="Slug">The slug of the game.</param>
/// <param name="Name">The full name of the game.</param>
/// <param name="Gainers">The cards of the largest rises.</param>
/// <param name="Losers">The cards of the largest falls.</param>
/// <param name="Links">The ways into the game: its full lists while they are served, and its hub.</param>
public sealed record MoversOverviewGame(
    string Slug,
    string Name,
    IReadOnlyList<ItemGridEntry> Gainers,
    IReadOnlyList<ItemGridEntry> Losers,
    IReadOnlyList<MoversOverviewLink> Links);
