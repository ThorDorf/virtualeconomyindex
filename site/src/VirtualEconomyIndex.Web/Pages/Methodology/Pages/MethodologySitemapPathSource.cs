using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.Methodology.Pages;

/// <summary>Adds <c>/methodology/</c> to the static sitemap, with the change time of its content file; nothing while the hub has no document.</summary>
public sealed class MethodologySitemapPathSource(IContentDocumentService contentDocumentService) : StaticSitemapPathSource
{
    protected override async ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken)
    {
        var document = await contentDocumentService.GetByUrlPathAsync(MethodologyPaths.Hub, cancellationToken);
        return document is null ? [] : [new SitemapUrl(MethodologyPaths.Hub, document.ModifiedAtUtc)];
    }
}
