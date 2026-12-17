using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Seo.Metadata;

/// <summary>Registers the page metadata contract: the <c>Seo</c> options, the absolute URL builder and the SEO middleware pipeline.</summary>
public sealed class SeoMetadataModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddSeoMetadata(configuration);
    }
}
