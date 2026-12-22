using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.PathOfExile;

public static class PathOfExileServiceCollectionExtensions
{
    public static IServiceCollection AddPathOfExileConnector(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddMarketplaceConnector<PathOfExileConnector>(configuration);
        services.TryAddSingleton<IPathOfExileExchangeClient, PathOfExileExchangeClient>();
        services.TryAddSingleton<PathOfExileHourStore>();

        services.AddOptions<PathOfExileOptions>()
            .Bind(configuration.GetSection(PathOfExileOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        return services;
    }
}
