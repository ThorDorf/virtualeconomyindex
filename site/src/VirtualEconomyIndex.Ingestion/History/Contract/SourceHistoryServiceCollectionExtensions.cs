using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.History.Contract;

public static class SourceHistoryServiceCollectionExtensions
{
    /// <summary>
    /// Builds the client's named HTTP client (<see cref="MarketplaceConnectorServiceCollectionExtensions.AddConnectorHttpClient"/>,
    /// configured under <c>Connectors:&lt;StaticConnectorName&gt;</c>) and registers the client as a singleton and as
    /// <see cref="ISourceHistoryClient"/>.
    /// </summary>
    public static IServiceCollection AddSourceHistoryClient<TClient>(this IServiceCollection services, IConfiguration configuration)
        where TClient : class, ISourceHistoryClient, INamedConnector
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddConnectorHttpClient(configuration, TClient.StaticConnectorName);
        services.TryAddSingleton<TClient>();
        services.AddSingleton<ISourceHistoryClient>(serviceProvider => serviceProvider.GetRequiredService<TClient>());
        return services;
    }
}
