using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Seo.IndexNow;

/// <summary>Registers the IndexNow options and client; the key file endpoint is found as an <see cref="IEndpointModule"/>.</summary>
public sealed class IndexNowModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddIndexNow(configuration);
    }
}
