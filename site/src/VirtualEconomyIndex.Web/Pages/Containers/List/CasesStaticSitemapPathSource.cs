using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.Containers.List;

/// <summary>The sitemap entry of the list of each released game that has cases (convention W13).</summary>
public sealed class CasesStaticSitemapPathSource(IGameListQuery gameListQuery, IContainerListQuery containerListQuery, TimeProvider timeProvider) : StaticSitemapPathSource
{
    protected override async ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken)
    {
        var games = await gameListQuery.GetAsync(cancellationToken);
        var today = DateTime.SpecifyKind(timeProvider.GetUtcNow().UtcDateTime.Date, DateTimeKind.Utc);
        var urls = new List<SitemapUrl>();
        foreach (var game in games.Games)
        {
            if (await containerListQuery.GetAsync(game.Slug, ContainerListSort.NameAscending, new PagedRequest(1, 1), cancellationToken) is { TotalCount: > 0 })
            {
                urls.Add(new SitemapUrl(GameHubPaths.Cases(game.Slug), today));
            }
        }

        return urls;
    }
}
