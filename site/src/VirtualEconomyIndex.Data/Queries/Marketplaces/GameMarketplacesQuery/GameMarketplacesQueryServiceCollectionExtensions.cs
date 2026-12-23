#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Data.Queries.Marketplaces;

public static class GameMarketplacesQueryServiceCollectionExtensions
{
    /// <summary>Registers <see cref="IGameMarketplacesQuery"/> (scoped) and what it reads from. Safe to call many times.</summary>
    public static IServiceCollection AddGameMarketplacesQuery(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddQueryInfrastructure(configuration);
        services.AddGameListQuery(configuration);
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<IGameMarketplacesQuery, GameMarketplacesQuery>();
        return services;
    }
}
