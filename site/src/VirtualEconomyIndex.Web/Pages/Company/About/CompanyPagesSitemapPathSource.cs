using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Features.Content.FrontMatter;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.Company.About;

/// <summary>
/// The company pages in the <c>static</c> sitemap. A page is listed only while its content file is published, so a draft
/// (a 404 page) never reaches the sitemap; its last change is the document's modified time.
/// </summary>
public sealed class CompanyPagesSitemapPathSource(IContentDocumentService contentDocumentService) : StaticSitemapPathSource
{
    protected override async ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken)
    {
        var urls = new List<SitemapUrl>();
        foreach (var path in CompanyPageModel.Paths)
        {
            var document = await contentDocumentService.GetByUrlPathAsync(path, cancellationToken);
            if (document is not null && document.FrontMatter.Status == ContentStatus.Published)
            {
                urls.Add(new SitemapUrl(path, document.ModifiedAtUtc));
            }
        }

        return urls;
    }
}
