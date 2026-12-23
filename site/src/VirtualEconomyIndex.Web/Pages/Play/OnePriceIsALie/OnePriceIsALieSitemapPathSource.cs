using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.Play.OnePriceIsALie;

/// <summary>
/// Adds the page to the static sitemap once it has a round, with the day of that round. When the rounds cannot be read it is
/// left out, so the sitemap still lists every other page; the failure is logged.
/// </summary>
public sealed partial class OnePriceIsALieSitemapPathSource(OnePriceIsALieRounds rounds, ILogger<OnePriceIsALieSitemapPathSource> logger) : StaticSitemapPathSource
{
    protected override async ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await rounds.GetDailyAsync(cancellationToken) is { } round
                ? [new SitemapUrl(OnePriceIsALieModel.PagePath, DailyRounds.DayOf(round).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc))]
                : [];
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogRoundsUnreadable(exception);
            return [];
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "One price is a lie is left out of the sitemap because its rounds could not be read.")]
    private partial void LogRoundsUnreadable(Exception exception);
}
