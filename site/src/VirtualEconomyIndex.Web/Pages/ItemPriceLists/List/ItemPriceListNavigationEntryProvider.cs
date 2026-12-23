using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>The first price lists of every released game among the pages of the game, each only while it is served; a failed read leaves them out.</summary>
public sealed partial class ItemPriceListNavigationEntryProvider(
    IGameListQuery gameListQuery,
    ItemPriceListReader reader,
    IOptions<ItemPriceListOptions> options,
    IStringLocalizer<ItemPriceListModel> text,
    ILogger<ItemPriceListNavigationEntryProvider> logger) : INavigationEntryProvider
{
    private const int FirstOrder = 40;

    public async ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken)
    {
        try
        {
            var entries = new List<NavigationEntry>();
            foreach (var game in (await gameListQuery.GetAsync(cancellationToken)).Games)
            {
                if (!options.Value.Games.TryGetValue(game.Slug, out var settings))
                {
                    continue;
                }

                var order = FirstOrder;
                foreach (var listSlug in settings.Lists.OrderBy(list => list.Value.SortOrder).Select(list => list.Key).Take(options.Value.NavigationListCount))
                {
                    if (await reader.ReadAsync(game.Slug, listSlug, cancellationToken) is { Rows.Count: > 0 })
                    {
                        entries.Add(new NavigationEntry(
                            NavigationArea.Game,
                            text.KeyForGame(listSlug + ".LinkText", game.Slug),
                            typeof(ItemPriceListModel),
                            ItemPriceListReader.PathOf(game.Slug, listSlug),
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

    [LoggerMessage(Level = LogLevel.Warning, Message = "The price lists are left out of the navigation because they could not be read.")]
    private partial void LogUnreadable(Exception exception);
}
