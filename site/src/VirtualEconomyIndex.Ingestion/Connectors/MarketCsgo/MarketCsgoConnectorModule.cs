using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Ingestion.Connectors.MarketCsgo;

/// <summary>Registers the Market.CSGO connector when the host scans for feature modules.</summary>
public sealed class MarketCsgoConnectorModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddMarketCsgoConnector(configuration);
    }
}
