using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Ingestion.GameUpdates;

/// <summary>Registers the Steam news feed client; found by assembly scanning.</summary>
public sealed class SteamNewsFeedModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddSteamNewsFeed(configuration);
    }
}
