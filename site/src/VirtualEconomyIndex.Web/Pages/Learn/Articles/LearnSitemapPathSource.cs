using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.Learn.Articles;

/// <summary>
/// Adds <c>/learn/</c> to the static sitemap with the newest update date of its articles. The hub is left out while no article
/// is published, and when the list cannot be read, so the sitemap still lists every other page; the failure is logged.
/// </summary>
public sealed partial class LearnSitemapPathSource(
    IContentDocumentService contentDocumentService,
    ILogger<LearnSitemapPathSource> logger) : StaticSitemapPathSource
{
    protected override async ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken)
    {
        try
        {
            var articles = await ArticleList.ReadAllAsync(contentDocumentService, cancellationToken);
            return articles.Count == 0
                ? []
                : [new SitemapUrl(LearnPaths.Hub, articles.Max(article => article.UpdatedOn).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc))];
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogHubUnreadable(exception, LearnPaths.Hub);
            return [];
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The learn hub {Path} is left out of the sitemap because its articles could not be read.")]
    private partial void LogHubUnreadable(Exception exception, string path);
}
