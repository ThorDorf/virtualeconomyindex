using VirtualEconomyIndex.Api.Composition;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.Company.FreeData;

/// <summary>The documentation in the <c>static</c> sitemap, only while the data interface is switched on.</summary>
public sealed class FreeDataSitemapPathSource(IConfiguration configuration, TimeProvider timeProvider) : StaticSitemapPathSource
{
    protected override ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<SitemapUrl>>(
            configuration.GetValue<bool>(ApiOptions.EnabledKey)
                ? [new SitemapUrl(FreeDataModel.PagePath, timeProvider.GetUtcNow().UtcDateTime.Date)]
                : []);
}
