using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Seo.IndexStates;

namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>
/// The navigation of the game hubs: the header entry "Items", one game menu entry per released game and one footer entry
/// per category of the header game whose list is served. When the database cannot be read there are no entries, so that pages which need no
/// database (legal and error pages) still render.
/// </summary>
public sealed partial class GameHubNavigationEntryProvider(
    IGameListQuery gameListQuery,
    IGameHubQuery gameHubQuery,
    IPageIndexStateResolver indexStates,
    IOptions<GameHubOptions> options,
    ILogger<GameHubNavigationEntryProvider> logger) : INavigationEntryProvider
{
    private const int HeaderOrder = 10;
    private const int OrderStep = 10;

    public async ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await ReadEntriesAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogReadFailed(exception);
            return [];
        }
    }

    private async Task<IReadOnlyList<NavigationEntry>> ReadEntriesAsync(CancellationToken cancellationToken)
    {
        var games = (await gameListQuery.GetAsync(cancellationToken)).Games;
        var entries = games
            .Select((game, position) => new NavigationEntry(
                NavigationArea.HeaderGameMenu,
                game.Name,
                typeof(GameHubNavigation),
                GameHubPaths.Hub(game.Slug),
                (position + 1) * OrderStep,
                null))
            .ToList();

        var headerGameSlug = options.Value.HeaderGameSlug;
        if (!games.Any(game => string.Equals(game.Slug, headerGameSlug, StringComparison.Ordinal)))
        {
            return entries;
        }

        var hubPath = GameHubPaths.Hub(headerGameSlug);
        entries.Add(new NavigationEntry(NavigationArea.Header, GameHubNavigation.ItemsKey, typeof(GameHubNavigation), hubPath, HeaderOrder, null));

        var hub = await gameHubQuery.GetAsync(headerGameSlug, cancellationToken);
        if (hub is not null)
        {
            var categories = await GameHubCategories.LinkableAsync(hub, indexStates, cancellationToken);
            entries.AddRange(categories.Select((category, position) => new NavigationEntry(
                NavigationArea.Footer,
                category.Name,
                typeof(GameHubNavigation),
                GameHubPaths.Category(headerGameSlug, category.Path),
                (position + 1) * OrderStep,
                hubPath)));
        }

        return entries;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The game hub navigation could not be read; the header and footer show no game entries.")]
    private partial void LogReadFailed(Exception exception);
}
