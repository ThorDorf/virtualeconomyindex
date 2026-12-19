using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

public static class ContainerListQueryServiceCollectionExtensions
{
    /// <summary>Registers <see cref="IContainerListQuery"/> (scoped) and the query infrastructure it uses.</summary>
    public static IServiceCollection AddContainerListQuery(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddQueryInfrastructure(configuration);
        services.TryAddScoped<IContainerListQuery, ContainerListQuery>();
        return services;
    }
}
