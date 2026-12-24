using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.Games.Markets;

/// <summary>Adds the Markets page of each game to the static sitemap; a failed read leaves them out.</summary>
public sealed partial class MarketsSitemapPathSource(MarketsReader reader, TimeProvider timeProvider, ILogger<MarketsSitemapPathSource> logger) : StaticSitemapPathSource
{
    protected override async ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken)
    {
        try
        {
            return [.. (await reader.GetGamesAsync(cancellationToken)).Select(game => new SitemapUrl(MarketsPaths.Of(game.Slug), timeProvider.GetUtcNow().UtcDateTime.Date))];
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogUnreadable(exception);
            return [];
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The Markets pages are left out of the sitemap because the games could not be read.")]
    private partial void LogUnreadable(Exception exception);
}
