using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

public static class GameHubQueryServiceCollectionExtensions
{
    /// <summary>Registers <see cref="IGameHubQuery"/> (scoped) and the query infrastructure it uses.</summary>
    public static IServiceCollection AddGameHubQuery(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddQueryInfrastructure(configuration);
        services.TryAddScoped<IGameHubQuery, GameHubQuery>();
        return services;
    }
}
