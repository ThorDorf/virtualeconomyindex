using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Seo.StructuredData.ProfilePage;

/// <summary>Registers the builder of the <c>ProfilePage</c> and <c>Person</c> nodes of author pages.</summary>
public sealed class StructuredDataProfilePageModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddStructuredDataProfilePage(configuration);
    }
}
