namespace VirtualEconomyIndex.Web.Components.Navigation;

/// <summary>Makes the menus follow the game the visitor is in: a page of one game does not lead to the tools and lists of another.</summary>
public static class GameNavigation
{
    /// <summary>
    /// On a page of a game, the link to another game's hub becomes the link to this game's hub, and every other link and
    /// group of another game is left out. On a page of no game the entries stay as they are, without those that only belong in the menus of their game.
    /// </summary>
    /// <param name="entries">The entries of one area.</param>
    /// <param name="games">The entries of <see cref="NavigationArea.HeaderGameMenu"/>, whose paths are the hubs of the games.</param>
    /// <param name="currentGameSlug">The game of the page, or null.</param>
    public static IReadOnlyList<NavigationEntry> ForGame(IReadOnlyList<NavigationEntry> entries, IReadOnlyList<NavigationEntry> games, string? currentGameSlug)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(games);

        var currentHub = "/" + currentGameSlug + "/";
        if (games.All(game => game.Path != currentHub))
        {
            return entries.Any(entry => entry.IsOnlyInItsGame) ? [.. entries.Where(entry => !entry.IsOnlyInItsGame)] : entries;
        }

        var otherHubs = games.Select(game => game.Path).Where(path => path != currentHub).ToList();
        return entries
            .Select(entry => otherHubs.Contains(entry.Path) ? entry with { Path = currentHub } : entry)
            .Where(entry => !otherHubs.Any(hub => BelongsTo(entry.Path, hub) || BelongsTo(entry.ParentPath, hub)))
            .ToList();
    }

    private static bool BelongsTo(string? path, string hub) => path?.StartsWith(hub, StringComparison.Ordinal) == true;
}
