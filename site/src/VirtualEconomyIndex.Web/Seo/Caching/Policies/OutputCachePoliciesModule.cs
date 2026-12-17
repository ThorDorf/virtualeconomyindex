using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Seo.Caching.Policies;

/// <summary>Registers the named output cache policies of architecture section 3.3 and the cache tag page filter.</summary>
public sealed class OutputCachePoliciesModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddOutputCachePolicies(configuration);
    }
}
