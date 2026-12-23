using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.Games.LiveExchange;

/// <summary>Adds the page to the static sitemap, once the game is released; a failed read leaves it out.</summary>
public sealed partial class LiveExchangeSitemapPathSource(IGameListQuery gameListQuery, IOptions<LiveExchangeOptions> options, TimeProvider timeProvider, ILogger<LiveExchangeSitemapPathSource> logger) : StaticSitemapPathSource
{
    protected override async ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken)
    {
        try
        {
            var gameSlug = options.Value.GameSlug;
            return (await gameListQuery.GetAsync(cancellationToken)).Games.Any(game => game.Slug == gameSlug) ? [new SitemapUrl(LiveExchangePaths.Of(gameSlug), timeProvider.GetUtcNow().UtcDateTime.Date)] : [];
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogUnreadable(exception);
            return [];
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The live sales are left out of the sitemap because the games could not be read.")]
    private partial void LogUnreadable(Exception exception);
}
