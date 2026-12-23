using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Seo.IndexStates;

using VirtualEconomyIndex.Web.Pages.Movers.Overview;

namespace VirtualEconomyIndex.Web.Pages.Movers.List;

/// <summary>
/// The entry "What moved" among the pages of every released game whose page of gainers is served; that page leads on to the
/// losers. When the database cannot be read there are none, so that legal and error pages still render.
/// </summary>
public sealed partial class MoversNavigationEntryProvider(
    IGameListQuery gameListQuery,
    IPageIndexStateResolver indexStates,
    ILogger<MoversNavigationEntryProvider> logger) : INavigationEntryProvider
{
    /// <summary>The place of the entry among the pages of the game.</summary>
    public const int Order = 80;

    public async ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken)
    {
        try
        {
            var entries = new List<NavigationEntry>();
            foreach (var game in (await gameListQuery.GetAsync(cancellationToken)).Games)
            {
                var path = MoversPaths.Gainers(game.Slug);
                if (await indexStates.ResolveAsync(path, cancellationToken) != IndexState.Hidden)
                {
                    entries.Add(new NavigationEntry(NavigationArea.Game, "GameMovers", typeof(MoversNavigationEntryProvider), path, Order, GameHubPaths.Hub(game.Slug)) { InPlaceOf = MoversOverviewModel.PagePath });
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

    [LoggerMessage(Level = LogLevel.Warning, Message = "The index states of the movers pages could not be read; the navigation does not link them.")]
    private partial void LogReadFailed(Exception exception);
}
