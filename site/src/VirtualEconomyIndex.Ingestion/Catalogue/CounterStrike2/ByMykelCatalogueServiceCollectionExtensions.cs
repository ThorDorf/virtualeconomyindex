using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Catalogue.CounterStrike2;

public static class ByMykelCatalogueServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="ICounterStrike2CatalogueSource"/> and its named client, which has the same User-Agent, rate
    /// limiter, resilience and pause handlers as a marketplace connector.
    /// </summary>
    public static IServiceCollection AddByMykelCatalogue(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddConnectorHttpClient(configuration, ByMykelCatalogueClient.ConnectorName);
        services.AddOptions<ByMykelCatalogueOptions>()
            .Bind(configuration.GetSection(ByMykelCatalogueOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton<ICounterStrike2CatalogueSource, ByMykelCatalogueClient>();
        return services;
    }
}
