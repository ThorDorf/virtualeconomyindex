using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.AlbionOnlineData;

public static class AlbionOnlineDataServiceCollectionExtensions
{
    /// <summary>Registers one connector per city, the prices they share, the item list and the reader of the past trades.</summary>
    public static IServiceCollection AddAlbionOnlineDataConnectors(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddMarketplaceConnector<AlbionCaerleonConnector>(configuration);
        services.AddMarketplaceConnector<AlbionBridgewatchConnector>(configuration);
        services.AddMarketplaceConnector<AlbionFortSterlingConnector>(configuration);
        services.AddMarketplaceConnector<AlbionLymhurstConnector>(configuration);
        services.AddMarketplaceConnector<AlbionMartlockConnector>(configuration);
        services.AddMarketplaceConnector<AlbionThetfordConnector>(configuration);
        services.AddMarketplaceConnector<AlbionBrecilienConnector>(configuration);
        services.TryAddSingleton<AlbionOnlineItemList>();
        services.TryAddSingleton<AlbionOnlinePriceSnapshot>();
        services.TryAddSingleton<IAlbionOnlineTradeClient, AlbionOnlineTradeClient>();

        services.AddOptions<AlbionOnlineDataOptions>()
            .Bind(configuration.GetSection(AlbionOnlineDataOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        return services;
    }
}
