using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Seo.IndexStates;

/// <summary>Registers the resolver and the global index-state page filter.</summary>
public sealed class IndexStatesModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddIndexStates();
    }
}
