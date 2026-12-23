using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.EveSwaggerInterface;

public static class EveSwaggerInterfaceServiceCollectionExtensions
{
    /// <summary>Registers one connector per trade hub, and the reader of the item list and the daily trades.</summary>
    public static IServiceCollection AddEveSwaggerInterfaceConnectors(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddMarketplaceConnector<EveJitaConnector>(configuration);
        services.AddMarketplaceConnector<EveAmarrConnector>(configuration);
        services.AddMarketplaceConnector<EveDodixieConnector>(configuration);
        services.AddMarketplaceConnector<EveRensConnector>(configuration);
        services.AddMarketplaceConnector<EveHekConnector>(configuration);
        services.TryAddSingleton<IEveItemClient, EveItemClient>();

        services.AddOptions<EveSwaggerInterfaceOptions>()
            .Bind(configuration.GetSection(EveSwaggerInterfaceOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        return services;
    }
}
