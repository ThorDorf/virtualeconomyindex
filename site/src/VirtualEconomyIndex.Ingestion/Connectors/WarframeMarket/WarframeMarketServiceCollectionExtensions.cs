using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.WarframeMarket;

public static class WarframeMarketServiceCollectionExtensions
{
    public static IServiceCollection AddWarframeMarketConnector(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddMarketplaceConnector<WarframeMarketConnector>(configuration);
        services.AddConnectorHttpClient(configuration, WarframeMarketClient.HistoryClientName);
        services.TryAddSingleton<WarframeMarketClient>();
        services.AddOptions<WarframeMarketOptions>()
            .Bind(configuration.GetSection(WarframeMarketOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        return services;
    }
}
