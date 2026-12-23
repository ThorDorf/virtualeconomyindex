using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.Indexes.List;

/// <summary>The sitemap entry of the index list (convention W13).</summary>
public sealed class IndexesStaticSitemapPathSource(TimeProvider timeProvider) : StaticSitemapPathSource
{
    protected override ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken)
    {
        var today = DateTime.SpecifyKind(timeProvider.GetUtcNow().UtcDateTime.Date, DateTimeKind.Utc);
        IReadOnlyList<SitemapUrl> paths = [new SitemapUrl("/indexes/", today)];
        return ValueTask.FromResult(paths);
    }
}
