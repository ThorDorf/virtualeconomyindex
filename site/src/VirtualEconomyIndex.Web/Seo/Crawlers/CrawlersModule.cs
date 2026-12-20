using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Seo.Crawlers;

/// <summary>Registers the one crawler list of the site and its user-agent classifier (decision SEO-8).</summary>
public sealed class CrawlersModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddSeoCrawlers(configuration);
    }
}
