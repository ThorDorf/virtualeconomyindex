using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.CsFloat;

public static class CsFloatServiceCollectionExtensions
{
    public static IServiceCollection AddCsFloatConnector(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddMarketplaceConnector<CsFloatConnector>(configuration);

        services.AddOptions<CsFloatOptions>()
            .Bind(configuration.GetSection(CsFloatOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        return services;
    }
}
