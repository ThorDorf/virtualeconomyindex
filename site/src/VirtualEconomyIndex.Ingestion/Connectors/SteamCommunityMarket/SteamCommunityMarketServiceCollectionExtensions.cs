using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.SteamCommunityMarket;

public static class SteamCommunityMarketServiceCollectionExtensions
{
    public static IServiceCollection AddSteamCommunityMarketConnector(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddMarketplaceConnector<SteamCommunityMarketConnector>(configuration);

        services.AddOptions<SteamCommunityMarketOptions>()
            .Bind(configuration.GetSection(SteamCommunityMarketOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // Steam sets session cookies on its pages; the crawler is anonymous and must never send one back.
        services.AddHttpClient(SteamCommunityMarketConnector.StaticConnectorName)
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AutomaticDecompression = DecompressionMethods.All,
                UseCookies = false,
            });
        return services;
    }
}
