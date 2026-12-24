namespace VirtualEconomyIndex.Web.Components.Navigation;

/// <summary>Makes the bar follow the game the visitor is in: a page of one game leads to the pages of that game.</summary>
public static class GameNavigation
{
    /// <summary>The start page of the current game, or null on a page of no released game.</summary>
    /// <param name="games">The entries of <see cref="NavigationArea.HeaderGameMenu"/>, whose paths are the start pages of the games.</param>
    /// <param name="currentGameSlug">The game of the page, or null.</param>
    public static string? HubOf(IReadOnlyList<NavigationEntry> games, string? currentGameSlug)
    {
        ArgumentNullException.ThrowIfNull(games);

        var hub = "/" + currentGameSlug + "/";
        return games.Any(game => game.Path == hub) ? hub : null;
    }

    /// <summary>The pages of the game with this start page; empty for no game.</summary>
    /// <param name="entries">The entries of <see cref="NavigationArea.Game"/>.</param>
    /// <param name="hub">The result of <see cref="HubOf"/>.</param>
    public static IReadOnlyList<NavigationEntry> PagesOf(IReadOnlyList<NavigationEntry> entries, string? hub)
    {
        ArgumentNullException.ThrowIfNull(entries);

        return hub is null ? [] : entries.Where(entry => entry.ParentPath == hub).ToList();
    }
}
