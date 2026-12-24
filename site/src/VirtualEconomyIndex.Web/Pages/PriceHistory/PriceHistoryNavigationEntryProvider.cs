using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.PriceHistory.Analysis;

namespace VirtualEconomyIndex.Web.Pages.PriceHistory;

/// <summary>The entry "Price history" among the pages of a game that has them; a failed read leaves it out.</summary>
public sealed partial class PriceHistoryNavigationEntryProvider(PriceHistoryReader reader, IOptions<PriceHistoryOptions> options, ILogger<PriceHistoryNavigationEntryProvider> logger) : INavigationEntryProvider
{
    /// <summary>Beside the most traded items.</summary>
    private const int Order = 45;

    public async ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken)
    {
        try
        {
            var entries = new List<NavigationEntry>();
            foreach (var gameSlug in options.Value.Games.Keys)
            {
                if (await reader.ReadAsync(gameSlug, cancellationToken) is not null)
                {
                    entries.Add(new NavigationEntry(NavigationArea.Game, "LinkText", typeof(PriceHistoryTexts), PriceHistoryPaths.Wall(gameSlug), Order, GameHubPaths.Hub(gameSlug)));
                }
            }

            return entries;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogUnreadable(exception);
            return [];
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The price history pages are left out of the navigation because they could not be read.")]
    private partial void LogUnreadable(Exception exception);
}
