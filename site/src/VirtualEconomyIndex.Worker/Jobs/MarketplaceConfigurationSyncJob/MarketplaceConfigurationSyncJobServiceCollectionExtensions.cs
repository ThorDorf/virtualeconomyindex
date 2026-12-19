using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.MarketplaceConfigurationSyncJob;

public static class MarketplaceConfigurationSyncJobServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="MarketplaceConfigurationSyncJob"/>. The job reads <c>Marketplaces</c>, <c>Connectors</c> and
    /// <c>Indexes:Definitions</c> from <see cref="IConfiguration"/> at every step, so it has no options of its own; it needs
    /// <c>ICacheInvalidationEventWriter</c>, which its own module registers.
    /// </summary>
    public static IServiceCollection AddMarketplaceConfigurationSyncJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddBackgroundJob<MarketplaceConfigurationSyncJob>();
        return services;
    }
}
