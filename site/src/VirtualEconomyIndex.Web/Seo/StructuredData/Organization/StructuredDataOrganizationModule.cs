using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Seo.StructuredData.Organization;

/// <summary>Registers the builder of the site-wide <c>Organization</c> and <c>WebSite</c> nodes.</summary>
public sealed class StructuredDataOrganizationModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddStructuredDataOrganization(configuration);
    }
}
