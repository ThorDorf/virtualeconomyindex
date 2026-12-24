using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.PrimeSets;

/// <summary>Adds the page to the static sitemap.</summary>
public sealed class PrimeSetSitemapPathSource(PrimeSetPrices prices) : StaticSitemapPathSource
{
    protected override ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<SitemapUrl>>([new SitemapUrl(WhenToSellPrimeSetModel.Path, prices.LastDay.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc))]);
}
