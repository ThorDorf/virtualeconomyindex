using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Ingestion.Connectors.SteamGameCatalogue;

public static class SteamGameCatalogueServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="ISteamGameCatalogueSource"/>. The HTTP client is the one that
    /// <c>AddSteamCommunityMarketConnector</c> registers.
    /// </summary>
    public static IServiceCollection AddSteamGameCatalogue(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<SteamGameCatalogueOptions>()
            .Bind(configuration.GetSection(SteamGameCatalogueOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton<ISteamGameCatalogueSource, SteamGameCatalogueSource>();
        return services;
    }
}
