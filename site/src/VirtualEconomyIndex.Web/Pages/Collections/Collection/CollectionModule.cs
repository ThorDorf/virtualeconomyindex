using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Pages.Collections.Collection;

/// <summary>Registers the collection page (task WEB-031).</summary>
public sealed class CollectionModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddCollectionsCollection(configuration);
    }
}
