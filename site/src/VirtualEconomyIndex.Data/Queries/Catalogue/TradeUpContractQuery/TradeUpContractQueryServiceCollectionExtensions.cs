using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

public static class TradeUpContractQueryServiceCollectionExtensions
{
    /// <summary>Registers <see cref="ITradeUpContractQuery"/> (scoped) with the game list query it uses.</summary>
    public static IServiceCollection AddTradeUpContractQuery(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddGameListQuery(configuration);
        services.TryAddScoped<ITradeUpContractQuery, TradeUpContractQuery>();
        return services;
    }
}
