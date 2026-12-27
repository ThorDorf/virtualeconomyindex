using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.SteamInventory;

public static class SteamInventoryServiceCollectionExtensions
{
    /// <summary>Registers <see cref="ISteamInventoryClient"/> and its named client.</summary>
    public static IServiceCollection AddSteamInventory(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddConnectorHttpClient(configuration, SteamInventoryClient.ConnectorName)
            // Anonymous: no cookie is stored or sent (decision DATA-4).
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AutomaticDecompression = DecompressionMethods.All,
                UseCookies = false,
            })
            // The default log lines hold the address, and with it the profile.
            .RemoveAllLoggers();
        services.AddOptions<SteamInventoryOptions>()
            .Bind(configuration.GetSection(SteamInventoryOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton<ISteamInventoryClient, SteamInventoryClient>();
        services.TryAddSingleton<SteamInventoryText>();
        return services;
    }
}
