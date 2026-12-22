using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Ingestion.Connectors.HypixelSkyBlock;

/// <summary>Registers <see cref="HypixelSkyBlockConnector"/>; found by assembly scanning.</summary>
public sealed class HypixelSkyBlockConnectorModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddHypixelSkyBlockConnector(configuration);
    }
}
