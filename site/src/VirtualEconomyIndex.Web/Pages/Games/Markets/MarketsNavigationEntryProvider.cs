using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.Games.Hub;

namespace VirtualEconomyIndex.Web.Pages.Games.Markets;

/// <summary>The entry "Markets" among the pages of each game that has several marketplaces; a failed read leaves it out.</summary>
public sealed partial class MarketsNavigationEntryProvider(MarketsReader reader, ILogger<MarketsNavigationEntryProvider> logger) : INavigationEntryProvider
{
    private const int Order = 15;

    public async ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken)
    {
        try
        {
            return
            [
                .. (await reader.GetGamesAsync(cancellationToken)).Select(game => new NavigationEntry(
                    NavigationArea.Game, "LinkText", typeof(MarketsModel), MarketsPaths.Of(game.Slug), Order, GameHubPaths.Hub(game.Slug)) { InPlaceOf = MarketsPaths.Section }),
            ];
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogUnreadable(exception);
            return [];
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The Markets pages are left out of the navigation because the games could not be read.")]
    private partial void LogUnreadable(Exception exception);
}
