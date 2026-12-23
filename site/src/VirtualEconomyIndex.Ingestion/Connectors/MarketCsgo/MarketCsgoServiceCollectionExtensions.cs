using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.MarketCsgo;

public static class MarketCsgoServiceCollectionExtensions
{
    public static IServiceCollection AddMarketCsgoConnector(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddMarketplaceConnector<MarketCsgoConnector>(configuration);
        services.AddConnectorHttpClient(configuration, MarketCsgoConnector.SisterSitesClientName);
        return services;
    }
}
