using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Seo.CrawlerLogging;

/// <summary>Registers the crawler request log options, classifier and middleware at order 50 of the SEO pipeline.</summary>
public sealed class CrawlerLoggingModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddSeoCrawlerLogging(configuration);
    }
}
