using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.HypixelSkyBlock;

public static class HypixelSkyBlockServiceCollectionExtensions
{
    public static IServiceCollection AddHypixelSkyBlockConnector(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddMarketplaceConnector<HypixelSkyBlockConnector>(configuration);
        services.AddOptions<HypixelSkyBlockOptions>()
            .Bind(configuration.GetSection(HypixelSkyBlockOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        return services;
    }
}
