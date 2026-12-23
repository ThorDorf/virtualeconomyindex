using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.Collections.List;

/// <summary>The sitemap entry of the list of each released game that has collections (convention W13).</summary>
public sealed class CollectionsStaticSitemapPathSource(IGameListQuery gameListQuery, ICollectionListQuery collectionListQuery, TimeProvider timeProvider) : StaticSitemapPathSource
{
    protected override async ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken)
    {
        var games = await gameListQuery.GetAsync(cancellationToken);
        var today = DateTime.SpecifyKind(timeProvider.GetUtcNow().UtcDateTime.Date, DateTimeKind.Utc);
        var urls = new List<SitemapUrl>();
        foreach (var game in games.Games)
        {
            if (await collectionListQuery.GetAsync(game.Slug, cancellationToken) is { Collections.Count: > 0 })
            {
                urls.Add(new SitemapUrl(GameHubPaths.Collections(game.Slug), today));
            }
        }

        return urls;
    }
}
