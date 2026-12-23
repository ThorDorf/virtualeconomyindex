using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Pages.PriceHistory.Analysis;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.PriceHistory;

/// <summary>Adds the price history pages to the static sitemap; a failed read leaves them out.</summary>
public sealed partial class PriceHistorySitemapPathSource(PriceHistoryReader reader, IOptions<PriceHistoryOptions> options, ILogger<PriceHistorySitemapPathSource> logger) : StaticSitemapPathSource
{
    protected override async ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken)
    {
        var urls = new List<SitemapUrl>();
        foreach (var gameSlug in options.Value.Games.Keys)
        {
            try
            {
                if (await reader.ReadAsync(gameSlug, cancellationToken) is { } snapshot)
                {
                    urls.AddRange(snapshot.Groups.Keys.Append(snapshot.Bond.Slug).Concat(snapshot.Items.Select(item => item.Slug))
                        .Select(slug => PriceHistoryPaths.Detail(gameSlug, slug))
                        .Prepend(PriceHistoryPaths.Wall(gameSlug))
                        .Select(path => new SitemapUrl(path, snapshot.UpdatedAtUtc)));
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogUnreadable(exception, gameSlug);
            }
        }

        return urls;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The price history pages of {GameSlug} are left out of the sitemap because they could not be read.")]
    private partial void LogUnreadable(Exception exception, string gameSlug);
}
