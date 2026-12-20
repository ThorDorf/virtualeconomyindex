using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.Home.Shell;

/// <summary>
/// The sitemap entry of the home page (convention W13). Its last change is the newest update of the articles the page
/// lists, or the start of the current day (Coordinated Universal Time) when it lists none.
/// </summary>
public sealed class HomeStaticSitemapPathSource(
    IContentDocumentService contentDocumentService,
    IOptions<HomeShellOptions> options,
    TimeProvider timeProvider) : StaticSitemapPathSource
{
    public const string Path = "/";

    protected override async ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken)
    {
        var articles = await contentDocumentService.ListAsync(ContentType.Article, 1, cancellationToken);
        var newestUpdate = articles
            .OrderByDescending(article => article.PublishedOn ?? article.UpdatedOn)
            .Take(options.Value.LatestArticleCount)
            .Select(article => (DateOnly?)article.UpdatedOn)
            .Max();
        var lastModifiedUtc = newestUpdate is { } date
            ? date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)
            : timeProvider.GetUtcNow().UtcDateTime.Date;
        return [new SitemapUrl(Path, DateTime.SpecifyKind(lastModifiedUtc, DateTimeKind.Utc))];
    }
}
