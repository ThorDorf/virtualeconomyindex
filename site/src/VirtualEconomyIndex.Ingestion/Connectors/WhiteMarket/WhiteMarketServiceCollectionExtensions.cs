using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.WhiteMarket;

public static class WhiteMarketServiceCollectionExtensions
{
    public static IServiceCollection AddWhiteMarketConnector(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddMarketplaceConnector<WhiteMarketConnector>(configuration);
        return services;
    }
}
