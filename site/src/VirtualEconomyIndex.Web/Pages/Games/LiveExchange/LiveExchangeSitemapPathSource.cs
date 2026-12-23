using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.Games.LiveExchange;

/// <summary>Adds the page to the static sitemap, once the game is released.</summary>
public sealed class LiveExchangeSitemapPathSource(IGameListQuery gameListQuery, IOptions<LiveExchangeOptions> options, TimeProvider timeProvider) : StaticSitemapPathSource
{
    protected override async ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken)
    {
        var gameSlug = options.Value.GameSlug;
        return (await gameListQuery.GetAsync(cancellationToken)).Games.Any(game => game.Slug == gameSlug) ? [new SitemapUrl(LiveExchangePaths.Of(gameSlug), timeProvider.GetUtcNow().UtcDateTime.Date)] : [];
    }
}
