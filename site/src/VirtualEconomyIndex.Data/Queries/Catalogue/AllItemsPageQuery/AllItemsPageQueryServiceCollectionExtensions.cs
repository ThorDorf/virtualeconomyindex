using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

public static class AllItemsPageQueryServiceCollectionExtensions
{
    /// <summary>Registers <see cref="IAllItemsPageQuery"/> (scoped) and the query infrastructure it uses.</summary>
    public static IServiceCollection AddAllItemsPageQuery(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddQueryInfrastructure(configuration);
        services.TryAddScoped<IAllItemsPageQuery, AllItemsPageQuery>();
        return services;
    }
}
