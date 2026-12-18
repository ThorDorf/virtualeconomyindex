using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Seo.StructuredData.Case;

/// <summary>Registers the <c>Product</c> gate for case pages.</summary>
public sealed class StructuredDataCaseModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddStructuredDataCase(configuration);
    }
}
