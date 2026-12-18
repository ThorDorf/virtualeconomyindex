namespace VirtualEconomyIndex.Web.Seo.StructuredData.ItemList;

public static class StructuredDataItemListServiceCollectionExtensions
{
    public static IServiceCollection AddStructuredDataItemList(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddSingleton<IItemListNodeBuilder, ItemListNodeBuilder>();
        return services;
    }
}
