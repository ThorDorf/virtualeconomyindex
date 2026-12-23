using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

public static class MostValuableItemQueryServiceCollectionExtensions
{
    /// <summary>Registers <see cref="IMostValuableItemQuery"/> (scoped) and the query infrastructure it uses.</summary>
    public static IServiceCollection AddMostValuableItemQuery(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddQueryInfrastructure(configuration);
        services.TryAddScoped<IMostValuableItemQuery, MostValuableItemQuery>();
        return services;
    }
}
