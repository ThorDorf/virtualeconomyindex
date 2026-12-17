using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Seo.StructuredData.Product;

/// <summary>Registers the <c>Product</c> node builder for variant pages and the <c>WebPage</c> builder for item pages.</summary>
public sealed class StructuredDataProductModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddStructuredDataProduct(configuration);
    }
}
