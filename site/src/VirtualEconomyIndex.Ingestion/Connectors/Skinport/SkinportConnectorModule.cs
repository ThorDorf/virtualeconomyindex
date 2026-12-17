using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Ingestion.Connectors.Skinport;

/// <summary>Registers the Skinport connector when the host scans for feature modules.</summary>
public sealed class SkinportConnectorModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddSkinportConnector(configuration);
    }
}
