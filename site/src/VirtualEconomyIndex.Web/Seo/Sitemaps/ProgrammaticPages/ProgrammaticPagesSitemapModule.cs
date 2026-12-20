using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Seo.Sitemaps.ProgrammaticPages;

/// <summary>Registers the <c>programmatic</c> sitemap section (SEO-013).</summary>
public sealed class ProgrammaticPagesSitemapModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddProgrammaticPagesSitemap();
    }
}
