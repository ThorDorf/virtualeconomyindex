using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.Waxpeer;

public static class WaxpeerServiceCollectionExtensions
{
    public static IServiceCollection AddWaxpeerConnector(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddMarketplaceConnector<WaxpeerConnector>(configuration);
        services.AddSingleton<IWaxpeerItemClient, WaxpeerItemClient>();

        services.AddOptions<WaxpeerOptions>()
            .Bind(configuration.GetSection(WaxpeerOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        return services;
    }
}
