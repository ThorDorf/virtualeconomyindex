using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Seo.StructuredData.Core;

/// <summary>Registers the JSON-LD graph contributor and the shared node builders.</summary>
public sealed class StructuredDataCoreModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddStructuredDataCore(configuration);
    }
}
