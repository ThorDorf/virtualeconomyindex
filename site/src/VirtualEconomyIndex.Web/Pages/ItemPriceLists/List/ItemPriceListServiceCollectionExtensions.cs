using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

public static class ItemPriceListServiceCollectionExtensions
{
    public static IServiceCollection AddItemPriceLists(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddLocalization();
        services
            .AddOptions<ItemPriceListOptions>()
            .Bind(configuration.GetSection(ItemPriceListOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddScoped<ItemPriceListReader>();
        services.TryAddScoped<ItemPriceListViewBuilder>();
        services.TryAddScoped<ItemPriceListShowroomBuilder>();
        services.TryAddScoped<ItemPriceListMethodComparisonBuilder>();
        services.TryAddScoped<ItemPriceListRecipeComparisonBuilder>();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IStaticSitemapPathSource, ItemPriceListSitemapPathSource>());
        return services;
    }
}
