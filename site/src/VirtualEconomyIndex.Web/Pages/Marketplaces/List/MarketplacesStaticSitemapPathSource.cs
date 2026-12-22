using VirtualEconomyIndex.Web.Pages.Marketplaces.Profile;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.Marketplaces.List;

/// <summary>The sitemap entry of the marketplace list (convention W13).</summary>
public sealed class MarketplacesStaticSitemapPathSource(TimeProvider timeProvider) : StaticSitemapPathSource
{
    protected override ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken)
    {
        var today = DateTime.SpecifyKind(timeProvider.GetUtcNow().UtcDateTime.Date, DateTimeKind.Utc);
        IReadOnlyList<SitemapUrl> paths = [new SitemapUrl(MarketplaceProfileModel.MarketplaceListPath, today)];
        return ValueTask.FromResult(paths);
    }
}
