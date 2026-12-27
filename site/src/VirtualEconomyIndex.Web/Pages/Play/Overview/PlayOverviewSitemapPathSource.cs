using VirtualEconomyIndex.Web.Pages.Play.TradeOffer;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.Play.Overview;

/// <summary>
/// Adds the page to the static sitemap with the day of the newest rounds. When these cannot be read it is left out, so the
/// sitemap still lists every other page; the failure is logged.
/// </summary>
public sealed partial class PlayOverviewSitemapPathSource(TradeOfferRounds rounds, ILogger<PlayOverviewSitemapPathSource> logger) : StaticSitemapPathSource
{
    protected override async ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await rounds.GetDailyAsync(cancellationToken) is { } round
                ? [new SitemapUrl(PlayOverviewModel.PagePath, DailyRounds.DayOf(round).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc))]
                : [];
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogRoundsUnreadable(exception);
            return [];
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The page with the games to play is left out of the sitemap because its rounds could not be read.")]
    private partial void LogRoundsUnreadable(Exception exception);
}
