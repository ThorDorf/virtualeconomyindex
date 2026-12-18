using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Writing;

/// <summary>Registers the observation change writer; found by assembly scanning (architecture section 2.3).</summary>
public sealed class ObservationChangeWriterModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddObservationChangeWriter(configuration);
    }
}
