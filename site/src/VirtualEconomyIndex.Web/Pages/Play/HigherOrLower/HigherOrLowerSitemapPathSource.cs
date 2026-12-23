using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;

/// <summary>
/// Adds the page of every game that has a round to the static sitemap, with the day its newest round started. When the prices
/// cannot be read they are left out, so the sitemap still lists every other page; the failure is logged.
/// </summary>
public sealed partial class HigherOrLowerSitemapPathSource(
    HigherOrLowerGames games,
    ILogger<HigherOrLowerSitemapPathSource> logger) : StaticSitemapPathSource
{
    protected override async ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken)
    {
        try
        {
            var playable = await games.GetPlayableAsync(cancellationToken);
            return [.. playable.Select(game => new SitemapUrl(game.Path, game.RoundStartDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)))];
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogRoundsUnreadable(exception);
            return [];
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The pages of the price game are left out of the sitemap because their prices could not be read.")]
    private partial void LogRoundsUnreadable(Exception exception);
}
