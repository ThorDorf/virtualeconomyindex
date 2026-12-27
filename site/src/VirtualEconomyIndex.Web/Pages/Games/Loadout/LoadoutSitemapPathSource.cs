using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.Games.Loadout;

/// <summary>Adds the page of every colour to the static sitemap, once the game is released; a failed read leaves it out.</summary>
public sealed partial class LoadoutSitemapPathSource(IGameListQuery gameListQuery, IOptions<LoadoutOptions> options, TimeProvider timeProvider, ILogger<LoadoutSitemapPathSource> logger) : StaticSitemapPathSource
{
    protected override async ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken)
    {
        try
        {
            var gameSlug = options.Value.GameSlug;
            return (await gameListQuery.GetAsync(cancellationToken)).Games.Any(game => game.Slug == gameSlug) ? [.. options.Value.Colours.Select(colour => new SitemapUrl(LoadoutPaths.Of(gameSlug, colour), timeProvider.GetUtcNow().UtcDateTime.Date))] : [];
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogUnreadable(exception);
            return [];
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The loadouts are left out of the sitemap because the games could not be read.")]
    private partial void LogUnreadable(Exception exception);
}
