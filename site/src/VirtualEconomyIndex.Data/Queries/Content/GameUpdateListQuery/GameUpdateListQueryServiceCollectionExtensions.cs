using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Data.Queries.Content;

public static class GameUpdateListQueryServiceCollectionExtensions
{
    /// <summary>Registers <see cref="IGameUpdateListQuery"/> (scoped) and the query infrastructure it uses.</summary>
    public static IServiceCollection AddGameUpdateListQuery(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddQueryInfrastructure(configuration);
        services.TryAddScoped<IGameUpdateListQuery, GameUpdateListQuery>();
        return services;
    }
}
