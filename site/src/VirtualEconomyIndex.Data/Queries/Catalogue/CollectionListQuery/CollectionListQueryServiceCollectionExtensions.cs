using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

public static class CollectionListQueryServiceCollectionExtensions
{
    /// <summary>Registers <see cref="ICollectionListQuery"/> (scoped) and the query infrastructure it uses.</summary>
    public static IServiceCollection AddCollectionListQuery(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddQueryInfrastructure(configuration);
        services.TryAddScoped<ICollectionListQuery, CollectionListQuery>();
        return services;
    }
}
