using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace VirtualEconomyIndex.Data.Composition.CacheInvalidation;

/// <summary>Registers the cache invalidation listener (architecture section 3.4) when the host scans for feature modules.</summary>
public sealed class CacheInvalidationModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddCacheInvalidation(configuration);
    }
}
