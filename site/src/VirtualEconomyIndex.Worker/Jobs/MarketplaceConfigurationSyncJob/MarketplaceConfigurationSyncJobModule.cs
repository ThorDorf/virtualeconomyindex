using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.MarketplaceConfigurationSyncJob;

/// <summary>Registers <see cref="MarketplaceConfigurationSyncJob"/>; the host discovers it by assembly scanning (REPO-3).</summary>
public sealed class MarketplaceConfigurationSyncJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddMarketplaceConfigurationSyncJob(configuration);
    }
}
