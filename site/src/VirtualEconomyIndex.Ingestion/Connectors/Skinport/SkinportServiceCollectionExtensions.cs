using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.Skinport;

public static class SkinportServiceCollectionExtensions
{
    public static IServiceCollection AddSkinportConnector(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.TryAddSingleton<SkinportVersionPrices>();
        services.AddMarketplaceConnector<SkinportConnector>(configuration);
        return services;
    }
}
