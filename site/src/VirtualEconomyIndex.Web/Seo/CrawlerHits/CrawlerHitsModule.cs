using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Seo.CrawlerHits;

/// <summary>Registers the crawler hit recorder and its middleware at order 55 of the SEO pipeline (decision SEO-8).</summary>
public sealed class CrawlerHitsModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddSeoCrawlerHits(configuration);
    }
}
