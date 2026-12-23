using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.Universalis;

public static class UniversalisServiceCollectionExtensions
{
    /// <summary>Registers one connector per data centre, and the reader of the item list and the past sales.</summary>
    public static IServiceCollection AddUniversalisConnectors(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddMarketplaceConnector<UniversalisAetherConnector>(configuration);
        services.AddMarketplaceConnector<UniversalisLightConnector>(configuration);
        services.AddMarketplaceConnector<UniversalisManaConnector>(configuration);
        services.AddMarketplaceConnector<UniversalisMateriaConnector>(configuration);
        services.AddConnectorHttpClient(configuration, XivApiOptions.ConnectorName);
        services.TryAddSingleton<IUniversalisItemClient, UniversalisItemClient>();

        services.AddOptions<UniversalisOptions>()
            .Bind(configuration.GetSection(UniversalisOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddOptions<XivApiOptions>()
            .Bind(configuration.GetSection(XivApiOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        return services;
    }
}
