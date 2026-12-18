using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

public static class GameListQueryServiceCollectionExtensions
{
    /// <summary>Registers <see cref="IGameListQuery"/> (scoped) and the query infrastructure it uses.</summary>
    public static IServiceCollection AddGameListQuery(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddQueryInfrastructure(configuration);
        services.TryAddScoped<IGameListQuery, GameListQuery>();
        return services;
    }
}
