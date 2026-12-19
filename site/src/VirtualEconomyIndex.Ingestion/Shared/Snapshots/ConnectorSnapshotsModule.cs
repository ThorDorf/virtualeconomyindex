using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Ingestion.Shared;

/// <summary>Registers the connector folder of snapshots prepared in steps (decision DATA-9), always; found by assembly scanning.</summary>
public sealed class ConnectorSnapshotsModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddConnectorSnapshots(configuration);
    }
}
