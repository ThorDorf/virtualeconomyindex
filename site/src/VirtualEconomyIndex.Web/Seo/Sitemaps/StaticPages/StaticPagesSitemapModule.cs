using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

/// <summary>Registers the <c>static</c> sitemap section. Its page sources are registered by their own modules.</summary>
public sealed class StaticPagesSitemapModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddStaticPagesSitemap();
    }
}
