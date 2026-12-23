using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceBrackets;

/// <summary>Adds the lists within a budget of the released games to the static sitemap; a failed read leaves them out.</summary>
public sealed partial class ItemPriceBracketSitemapPathSource(
    IGameListQuery gameListQuery,
    ItemPriceBracketReader reader,
    IOptions<ItemPriceBracketOptions> options,
    ILogger<ItemPriceBracketSitemapPathSource> logger) : StaticSitemapPathSource
{
    protected override async ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken)
    {
        try
        {
            var urls = new List<SitemapUrl>();
            foreach (var game in (await gameListQuery.GetAsync(cancellationToken)).Games)
            {
                foreach (var listSlug in options.Value.SlugsOf(game.Slug))
                {
                    if (await reader.ReadAsync(game.Slug, listSlug, cancellationToken) is { } list)
                    {
                        urls.Add(new SitemapUrl(ItemPriceBracketOptions.PathOf(game.Slug, listSlug), list.Items.Max(item => item.ReferencePrice!.ObservedAtUtc)));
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

    [LoggerMessage(Level = LogLevel.Warning, Message = "The lists within a budget are left out of the sitemap because they could not be read.")]
    private partial void LogUnreadable(Exception exception);
}
