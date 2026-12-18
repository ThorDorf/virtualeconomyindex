using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.GameUpdates;

public static class SteamNewsFeedServiceCollectionExtensions
{
    /// <summary>Registers <see cref="IGameNewsFeedSource"/> and its named client, and binds <c>GameUpdates:Sources</c>.</summary>
    public static IServiceCollection AddSteamNewsFeed(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddConnectorHttpClient(configuration, SteamNewsFeedClient.ConnectorName)
            // The news feed is anonymous: no cookie is stored or sent (the same rule as the Steam market crawler).
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AutomaticDecompression = DecompressionMethods.All,
                UseCookies = false,
            });

        services.AddOptions<GameUpdateSourcesOptions>()
            .Bind(configuration.GetSection(GameUpdateSourcesOptions.SectionName));
        services.TryAddSingleton<IGameNewsFeedSource, SteamNewsFeedClient>();
        return services;
    }
}
