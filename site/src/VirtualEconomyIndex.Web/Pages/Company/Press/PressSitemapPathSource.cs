using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Features.Content.FrontMatter;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.Company.Press;

/// <summary>The press page in the static sitemap, while its text is published.</summary>
public sealed class PressSitemapPathSource(IContentDocumentService contentDocumentService) : StaticSitemapPathSource
{
    protected override async ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken)
    {
        var document = await contentDocumentService.GetByUrlPathAsync(PressPaths.Press, cancellationToken);
        return document is { FrontMatter.Status: ContentStatus.Published } ? [new SitemapUrl(PressPaths.Press, document.ModifiedAtUtc)] : [];
    }
}
