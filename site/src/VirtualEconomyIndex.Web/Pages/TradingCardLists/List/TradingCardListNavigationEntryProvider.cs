using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.Games.Hub;

namespace VirtualEconomyIndex.Web.Pages.TradingCardLists.List;

/// <summary>The first lists of cards of every released game among the pages of the game, each only while it is served; a failed read leaves them out.</summary>
public sealed partial class TradingCardListNavigationEntryProvider(
    IGameListQuery gameListQuery,
    TradingCardListReader reader,
    IOptions<TradingCardListOptions> options,
    ILogger<TradingCardListNavigationEntryProvider> logger) : INavigationEntryProvider
{
    private const int FirstOrder = 40;

    public async ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken)
    {
        try
        {
            var entries = new List<NavigationEntry>();
            foreach (var game in (await gameListQuery.GetAsync(cancellationToken)).Games)
            {
                var order = FirstOrder;
                foreach (var listSlug in options.Value.SlugsOf(game.Slug).Where(listSlug => listSlug != options.Value.GainersSlugOf(game.Slug)).Take(options.Value.NavigationListCount))
                {
                    if (await reader.ReadAsync(game.Slug, listSlug, cancellationToken) is not null)
                    {
                        entries.Add(new NavigationEntry(
                            NavigationArea.Game,
                            listSlug + ".Choice",
                            typeof(TradingCardListModel),
                            options.Value.PathOf(game.Slug, listSlug),
                            order++,
                            GameHubPaths.Hub(game.Slug)));
                    }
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

    [LoggerMessage(Level = LogLevel.Warning, Message = "The lists of cards are left out of the navigation because they could not be read.")]
    private partial void LogUnreadable(Exception exception);
}
