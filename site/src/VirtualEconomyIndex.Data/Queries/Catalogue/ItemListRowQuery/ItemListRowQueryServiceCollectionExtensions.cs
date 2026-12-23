using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

public static class ItemListRowQueryServiceCollectionExtensions
{
    /// <summary>Registers <see cref="IItemListRowQuery"/> (scoped) and the query infrastructure it uses.</summary>
    public static IServiceCollection AddItemListRowQuery(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddQueryInfrastructure(configuration);
        services.TryAddScoped<IItemListRowQuery, ItemListRowQuery>();
        return services;
    }
}
