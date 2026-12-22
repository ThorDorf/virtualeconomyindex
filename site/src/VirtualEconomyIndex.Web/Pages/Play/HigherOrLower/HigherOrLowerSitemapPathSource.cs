using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;

/// <summary>
/// Adds the game to the static sitemap with the day its newest round started. It is left out while there is no round, and
/// when the prices cannot be read, so the sitemap still lists every other page; the failure is logged.
/// </summary>
public sealed partial class HigherOrLowerSitemapPathSource(
    HigherOrLowerRoundReader roundReader,
    ILogger<HigherOrLowerSitemapPathSource> logger) : StaticSitemapPathSource
{
    protected override async ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken)
    {
        try
        {
            var round = await roundReader.ReadAsync(null, null, cancellationToken);
            return round is null
                ? []
                : [new SitemapUrl(HigherOrLowerModel.PagePath, (round.HasClosingPrices ? round.PriceDate.AddDays(1) : round.PriceDate).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc))];
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogRoundUnreadable(exception, HigherOrLowerModel.PagePath);
            return [];
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The page {Path} is left out of the sitemap because its prices could not be read.")]
    private partial void LogRoundUnreadable(Exception exception, string path);
}
