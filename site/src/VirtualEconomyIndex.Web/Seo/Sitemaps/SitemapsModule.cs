using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Seo.Sitemaps;

/// <summary>Registers the sitemap services. The endpoints are mapped by <see cref="SitemapEndpointModule"/>.</summary>
public sealed class SitemapsModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddSitemaps(configuration);
    }
}
