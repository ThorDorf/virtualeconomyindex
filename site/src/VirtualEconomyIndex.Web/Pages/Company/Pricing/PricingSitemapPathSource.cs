using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.Company.Pricing;

/// <summary>The pricing page in the <c>static</c> sitemap, only while it is indexable (<c>Features:Billing</c>).</summary>
public sealed class PricingSitemapPathSource(IConfiguration configuration, TimeProvider timeProvider) : StaticSitemapPathSource
{
    protected override ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<SitemapUrl>>(
            configuration.GetValue<bool>(PricingModel.BillingEnabledKey)
                ? [new SitemapUrl(PricingModel.PricingPath, timeProvider.GetUtcNow().UtcDateTime.Date)]
                : []);
}
