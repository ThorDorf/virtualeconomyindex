using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Web.Pages.ItemLists.List;

public static class ListServiceCollectionExtensions
{
    /// <summary>Registers the options, the filters and the helpers of the item list pages.</summary>
    public static IServiceCollection AddItemListsList(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<ItemListOptions>()
            .Bind(configuration.GetSection(ItemListOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddLocalization();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IItemListFilterDefinition, RarityFilterDefinition>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IItemListFilterDefinition, ExteriorFilterDefinition>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IItemListFilterDefinition, PriceFromFilterDefinition>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IItemListFilterDefinition, PriceToFilterDefinition>());
        services.TryAddScoped<ItemListFilterBarBuilder>();
        services.TryAddScoped<ItemListNeighbours>();
        services.TryAddScoped<ItemListPageServices>();
        return services;
    }
}
