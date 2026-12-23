using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.Games.Hub;

namespace VirtualEconomyIndex.Web.Pages.Games.LiveExchange;

/// <summary>The entry "Live" among the pages of the game, once the game is released.</summary>
public sealed class LiveExchangeNavigationEntryProvider(IGameListQuery gameListQuery, IOptions<LiveExchangeOptions> options) : INavigationEntryProvider
{
    /// <summary>Before the price history.</summary>
    private const int Order = 40;

    public async ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken)
    {
        var gameSlug = options.Value.GameSlug;
        return (await gameListQuery.GetAsync(cancellationToken)).Games.Any(game => game.Slug == gameSlug)
            ? [new NavigationEntry(NavigationArea.Game, "LinkText", typeof(LiveExchangeModel), LiveExchangePaths.Of(gameSlug), Order, GameHubPaths.Hub(gameSlug))]
            : [];
    }
}
