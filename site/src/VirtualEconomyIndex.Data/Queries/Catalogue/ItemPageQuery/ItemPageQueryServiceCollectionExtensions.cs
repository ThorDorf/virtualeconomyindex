using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

public static class ItemPageQueryServiceCollectionExtensions
{
    /// <summary>Registers <see cref="IItemPageQuery"/> (scoped) and the query infrastructure it uses.</summary>
    public static IServiceCollection AddItemPageQuery(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddQueryInfrastructure(configuration);
        services.TryAddScoped<IItemPageQuery, ItemPageQuery>();
        return services;
    }
}
