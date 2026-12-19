using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Health;

/// <summary>Registers the connector health recorder, always.</summary>
public sealed class ConnectorHealthRecorderModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddConnectorHealthRecorder(configuration);
    }
}
