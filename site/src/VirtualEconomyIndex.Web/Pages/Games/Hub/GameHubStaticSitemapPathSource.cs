using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>
/// The sitemap entries of the game hubs (convention W13), one per released game. A hub shows the daily close, so its last
/// change is the start of the current day (Coordinated Universal Time).
/// </summary>
public sealed class GameHubStaticSitemapPathSource(IGameListQuery gameListQuery, TimeProvider timeProvider) : StaticSitemapPathSource
{
    protected override async ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken)
    {
        var games = await gameListQuery.GetAsync(cancellationToken);
        var today = DateTime.SpecifyKind(timeProvider.GetUtcNow().UtcDateTime.Date, DateTimeKind.Utc);
        return games.Games.Select(game => new SitemapUrl(GameHubPaths.Hub(game.Slug), today)).ToList();
    }
}
