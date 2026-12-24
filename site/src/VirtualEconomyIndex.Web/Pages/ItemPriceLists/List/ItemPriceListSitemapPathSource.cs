using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>Adds the price lists of the released games that have prices to the static sitemap; a failed read leaves them out.</summary>
public sealed partial class ItemPriceListSitemapPathSource(
    IGameListQuery gameListQuery,
    ItemPriceListReader reader,
    IOptions<ItemPriceListOptions> options,
    ILogger<ItemPriceListSitemapPathSource> logger) : StaticSitemapPathSource
{
    protected override async ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken)
    {
        try
        {
            var urls = new List<SitemapUrl>();
            foreach (var game in (await gameListQuery.GetAsync(cancellationToken)).Games)
            {
                if (!options.Value.Games.TryGetValue(game.Slug, out var settings))
                {
                    continue;
                }

                foreach (var listSlug in settings.Lists.OrderBy(list => list.Value.SortOrder).Select(list => list.Key))
                {
                    if (await reader.ReadAsync(game.Slug, listSlug, cancellationToken) is { Rows.Count: > 0 } list)
                    {
                        urls.Add(new SitemapUrl(ItemPriceListReader.PathOf(game.Slug, listSlug), list.LastDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)));
                    }
                }
            }

            return urls;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogUnreadable(exception);
            return [];
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The price lists are left out of the sitemap because they could not be read.")]
    private partial void LogUnreadable(Exception exception);
}
