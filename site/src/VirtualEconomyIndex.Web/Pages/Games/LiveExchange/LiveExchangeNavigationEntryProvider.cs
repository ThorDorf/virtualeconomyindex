using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.Games.Hub;

namespace VirtualEconomyIndex.Web.Pages.Games.LiveExchange;

/// <summary>The entry "Live" among the pages of the game, once the game is released; a failed read leaves it out.</summary>
public sealed partial class LiveExchangeNavigationEntryProvider(IGameListQuery gameListQuery, IOptions<LiveExchangeOptions> options, ILogger<LiveExchangeNavigationEntryProvider> logger) : INavigationEntryProvider
{
    /// <summary>Before the price history.</summary>
    private const int Order = 40;

    public async ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken)
    {
        try
        {
            var gameSlug = options.Value.GameSlug;
            return (await gameListQuery.GetAsync(cancellationToken)).Games.Any(game => game.Slug == gameSlug)
                ? [new NavigationEntry(NavigationArea.Game, "LinkText", typeof(LiveExchangeModel), LiveExchangePaths.Of(gameSlug), Order, GameHubPaths.Hub(gameSlug))]
                : [];
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogUnreadable(exception);
            return [];
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The live sales are left out of the navigation because the games could not be read.")]
    private partial void LogUnreadable(Exception exception);
}
