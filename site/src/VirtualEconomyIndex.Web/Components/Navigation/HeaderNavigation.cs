namespace VirtualEconomyIndex.Web.Components.Navigation;

/// <summary>
/// The header links as a page of one game shows them. The entries are made for the first game: on a page of another game the
/// link to that game's hub leads to the hub of the current one, and links to pages only the first game has are left out.
/// </summary>
public static class HeaderNavigation
{
    public static async Task<IReadOnlyList<NavigationEntry>> GetHeaderEntriesAsync(this INavigationService navigation, string? currentGameSlug, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(navigation);

        var entries = await navigation.GetEntriesAsync(NavigationArea.Header, cancellationToken);
        if (string.IsNullOrEmpty(currentGameSlug))
        {
            return entries;
        }

        var currentHubPath = $"/{currentGameSlug}/";
        var otherHubPaths = (await navigation.GetEntriesAsync(NavigationArea.HeaderGameMenu, cancellationToken))
            .Select(game => game.Path)
            .Where(path => path != currentHubPath)
            .ToList();
        return entries
            .Select(entry => otherHubPaths.Contains(entry.Path) ? entry with { Path = currentHubPath } : entry)
            .Where(entry => !otherHubPaths.Exists(path => entry.Path.StartsWith(path, StringComparison.Ordinal)))
            .ToList();
    }
}
