using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Ingestion.History.SteamListingHistory;

/// <summary>Registers the Steam Community Market listing-page history client when the host scans for feature modules.</summary>
public sealed class SteamListingHistoryModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddSteamListingHistoryClient(configuration);
    }
}
