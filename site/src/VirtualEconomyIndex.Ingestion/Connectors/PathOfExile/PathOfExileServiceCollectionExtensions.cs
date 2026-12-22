using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.PathOfExile;

public static class PathOfExileServiceCollectionExtensions
{
    public static IServiceCollection AddPathOfExileConnector(this IServiceCollection services, IConfiguration configuration) =>
        services.AddExchangeConnector<PathOfExileConnector>(configuration);

    public static IServiceCollection AddPathOfExile2Connector(this IServiceCollection services, IConfiguration configuration) =>
        services.AddExchangeConnector<PathOfExile2Connector>(configuration);

    private static IServiceCollection AddExchangeConnector<TConnector>(this IServiceCollection services, IConfiguration configuration)
        where TConnector : PathOfExileExchangeConnector, INamedConnector
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddMarketplaceConnector<TConnector>(configuration);
        services.TryAddSingleton<IPathOfExileExchangeClient, PathOfExileExchangeClient>();
        services.TryAddSingleton<PathOfExileHourStore>();

        services.AddOptions<PathOfExileOptions>(TConnector.StaticConnectorName)
            .Bind(configuration.GetSection($"Connectors:{TConnector.StaticConnectorName}"))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        return services;
    }
}
