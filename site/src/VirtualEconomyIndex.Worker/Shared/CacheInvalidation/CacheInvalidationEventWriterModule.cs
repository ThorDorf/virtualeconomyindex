using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.CacheInvalidation;

/// <summary>Registers the cache invalidation event writer when the host scans for feature modules.</summary>
public sealed class CacheInvalidationEventWriterModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddCacheInvalidationEventWriter();
    }
}
