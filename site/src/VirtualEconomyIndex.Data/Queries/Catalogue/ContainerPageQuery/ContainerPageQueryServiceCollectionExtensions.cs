using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

public static class ContainerPageQueryServiceCollectionExtensions
{
    /// <summary>Registers <see cref="IContainerPageQuery"/> (scoped) and the query infrastructure it uses.</summary>
    public static IServiceCollection AddContainerPageQuery(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddQueryInfrastructure(configuration);
        services.TryAddScoped<IContainerPageQuery, ContainerPageQuery>();
        return services;
    }
}
