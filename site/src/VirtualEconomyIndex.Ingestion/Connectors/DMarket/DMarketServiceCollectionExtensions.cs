using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.DMarket;

public static class DMarketServiceCollectionExtensions
{
    public static IServiceCollection AddDMarketConnector(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddMarketplaceConnector<DMarketConnector>(configuration);
        services.AddHttpClient(DMarketConnector.StaticConnectorName)
            .AddHttpMessageHandler(serviceProvider => new DMarketSigningHandler(
                serviceProvider.GetRequiredService<IOptionsMonitor<ConnectorOptions>>(),
                serviceProvider.GetRequiredService<TimeProvider>()));

        services.AddOptions<DMarketOptions>()
            .Bind(configuration.GetSection(DMarketOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        return services;
    }
}
