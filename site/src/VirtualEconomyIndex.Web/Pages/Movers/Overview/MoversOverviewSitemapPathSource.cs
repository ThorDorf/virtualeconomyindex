using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Pages.Movers.List;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Pages.Movers.Overview;

/// <summary>
/// Adds <c>/movers/</c> to the static sitemap with the time of its newest list, once a game has a move. When the lists cannot be
/// read it is left out, so the sitemap still lists every other page; the failure is logged.
/// </summary>
public sealed partial class MoversOverviewSitemapPathSource(
    IMoversOverviewQuery overviewQuery,
    IOptions<MoversListOptions> options,
    ILogger<MoversOverviewSitemapPathSource> logger) : StaticSitemapPathSource
{
    protected override async ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken)
    {
        try
        {
            var overview = await overviewQuery.GetAsync(options.Value.OverviewItemsPerDirection, options.Value.OverviewWallItemCount, cancellationToken);
            return overview.CalculatedAtUtc is { } calculatedAtUtc ? [new SitemapUrl(MoversOverviewModel.PagePath, calculatedAtUtc)] : [];
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogListsUnreadable(exception, MoversOverviewModel.PagePath);
            return [];
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The page {Path} is left out of the sitemap because its lists could not be read.")]
    private partial void LogListsUnreadable(Exception exception, string path);
}
