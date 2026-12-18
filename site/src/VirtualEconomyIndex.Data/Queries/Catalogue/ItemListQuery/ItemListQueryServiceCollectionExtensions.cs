using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

public static class ItemListQueryServiceCollectionExtensions
{
    /// <summary>Registers <see cref="IItemListQuery"/> (scoped) and the query infrastructure it uses.</summary>
    public static IServiceCollection AddItemListQuery(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddQueryInfrastructure(configuration);
        services.TryAddScoped<IItemListQuery, ItemListQuery>();
        return services;
    }
}
