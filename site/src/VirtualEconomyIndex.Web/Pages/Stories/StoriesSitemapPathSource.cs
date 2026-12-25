using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.Stories;

/// <summary>Adds the page of the newest story to the static sitemap.</summary>
public sealed class StoriesSitemapPathSource(TimeProvider timeProvider) : StaticSitemapPathSource
{
    protected override ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<SitemapUrl>>([new SitemapUrl(StoryPaths.Newest, timeProvider.GetUtcNow().UtcDateTime.Date)]);
}
