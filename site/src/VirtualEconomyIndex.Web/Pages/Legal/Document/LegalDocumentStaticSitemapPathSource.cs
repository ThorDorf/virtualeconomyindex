using System.Data.Common;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Features.Content.FrontMatter;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.Legal.Document;

/// <summary>
/// The five legal paths of the static sitemap section. A path whose file is missing or a draft is left out. When the
/// database does not answer, the legal paths are left out and a warning is logged, so that one source never fails the
/// whole sitemap section.
/// </summary>
public sealed partial class LegalDocumentStaticSitemapPathSource(
    IContentDocumentService contentDocumentService,
    ILogger<LegalDocumentStaticSitemapPathSource> logger) : StaticSitemapPathSource
{
    protected override async ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken)
    {
        var urls = new List<SitemapUrl>();
        foreach (var documentSlug in LegalDocumentSlugs.All)
        {
            var urlPath = LegalDocumentSlugs.UrlPathFor(documentSlug);
            ContentDocument? document;
            try
            {
                document = await contentDocumentService.GetByUrlPathAsync(urlPath, cancellationToken);
            }
            catch (DbException exception)
            {
                LogDatabaseUnavailable(urlPath, exception.Message);
                return urls;
            }

            if (document is null || document.FrontMatter.Status == ContentStatus.Draft)
            {
                continue;
            }

            urls.Add(new SitemapUrl(urlPath, document.ModifiedAtUtc));
        }

        return urls;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The legal page {UrlPath} is left out of the sitemap because the database did not answer: {Problem}")]
    private partial void LogDatabaseUnavailable(string urlPath, string problem);
}
