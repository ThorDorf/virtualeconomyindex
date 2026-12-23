using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.Collections.List;

/// <summary>The sitemap entry of the list of each released game (convention W13).</summary>
public sealed class CollectionsStaticSitemapPathSource(IGameListQuery gameListQuery, TimeProvider timeProvider) : StaticSitemapPathSource
{
    protected override async ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken)
    {
        var games = await gameListQuery.GetAsync(cancellationToken);
        var today = DateTime.SpecifyKind(timeProvider.GetUtcNow().UtcDateTime.Date, DateTimeKind.Utc);
        return games.Games.Select(game => new SitemapUrl(GameHubPaths.Collections(game.Slug), today)).ToList();
    }
}
