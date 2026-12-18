using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Seo.StructuredData.ItemList;

/// <summary>Registers the <c>CollectionPage</c> and <c>ItemList</c> node builder for collection, list and movers pages.</summary>
public sealed class StructuredDataItemListModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddStructuredDataItemList(configuration);
    }
}
