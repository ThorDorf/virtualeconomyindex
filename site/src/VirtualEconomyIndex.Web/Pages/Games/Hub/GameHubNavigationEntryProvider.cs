using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.AllItems.List;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>
/// The navigation every released game has: its place in the menu of games, and among its own pages the start page and the list
/// of all items. When the database cannot be read there are no entries, so that pages which need no database (legal and error
/// pages) still render.
/// </summary>
public sealed partial class GameHubNavigationEntryProvider(
    IGameListQuery gameListQuery,
    IAllItemsPageQuery allItemsPageQuery,
    IStringLocalizer<AllItemsModel> allItemsText,
    ILogger<GameHubNavigationEntryProvider> logger) : INavigationEntryProvider
{
    private const int OrderStep = 10;
    private const int OverviewOrder = 0;
    private const int AllItemsOrder = 10;

    public async ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken)
    {
        try
        {
            var entries = new List<NavigationEntry>();
            var order = 0;
            foreach (var game in (await gameListQuery.GetAsync(cancellationToken)).Games)
            {
                var hubPath = GameHubPaths.Hub(game.Slug);
                entries.Add(new NavigationEntry(NavigationArea.HeaderGameMenu, game.Name, typeof(GameHubNavigation), hubPath, order += OrderStep, null));
                entries.Add(new NavigationEntry(NavigationArea.Game, GameHubNavigation.OverviewKey, typeof(GameHubNavigation), hubPath, OverviewOrder, hubPath));

                // The list is empty until the first item page of the game is released.
                if ((await allItemsPageQuery.GetAsync(game.Slug, AllItemsSort.PriceDescending, AllItemsFilter.None, 1, cancellationToken))?.TotalCount > 0)
                {
                    entries.Add(new NavigationEntry(
                        NavigationArea.Game,
                        allItemsText.KeyForGame("BreadcrumbAllItems", game.Slug),
                        typeof(AllItemsModel),
                        GameHubPaths.AllItems(game.Slug),
                        AllItemsOrder,
                        hubPath));
                }
            }

            return entries;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogReadFailed(exception);
            return [];
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The game hub navigation could not be read; the header shows no games.")]
    private partial void LogReadFailed(Exception exception);
}
