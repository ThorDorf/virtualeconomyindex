using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.Scryfall;

public static class ScryfallServiceCollectionExtensions
{
    /// <summary>
    /// Registers the Scryfall connector. The connector is created with a <see cref="Lazy{T}"/> of
    /// <see cref="IConnectorDataDirectory"/>, so a service collection without <c>IHostEnvironment</c> and without the
    /// snapshot module can still create it; the folder is resolved only when a preparation or a fetch runs.
    /// </summary>
    public static IServiceCollection AddScryfallConnector(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<ScryfallConnectorOptions>()
            .Bind(configuration.GetSection(ScryfallConnectorOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton<IScryfallFileOpener, ScryfallFileOpener>();
        services.TryAddSingleton(serviceProvider => ActivatorUtilities.CreateInstance<ScryfallConnector>(
            serviceProvider,
            new Lazy<IConnectorDataDirectory>(() => serviceProvider.GetRequiredService<IConnectorDataDirectory>())));
        services.AddMarketplaceConnector<ScryfallConnector>(configuration);
        return services;
    }
}
