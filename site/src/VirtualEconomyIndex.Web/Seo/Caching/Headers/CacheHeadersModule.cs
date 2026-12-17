using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Seo.Caching.Headers;

/// <summary>Registers the cache headers of architecture sections 3.3 and 3.5: <c>Cache-Control</c>, <c>Last-Modified</c>, <c>ETag</c> and 304.</summary>
public sealed class CacheHeadersModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddCacheHeaders(configuration);
    }
}
