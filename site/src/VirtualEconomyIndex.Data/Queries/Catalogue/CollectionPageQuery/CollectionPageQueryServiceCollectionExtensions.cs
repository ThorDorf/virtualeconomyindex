using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

public static class CollectionPageQueryServiceCollectionExtensions
{
    /// <summary>Registers <see cref="ICollectionPageQuery"/> (scoped) and the query infrastructure it uses.</summary>
    public static IServiceCollection AddCollectionPageQuery(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddQueryInfrastructure(configuration);
        services.TryAddScoped<ICollectionPageQuery, CollectionPageQuery>();
        return services;
    }
}
