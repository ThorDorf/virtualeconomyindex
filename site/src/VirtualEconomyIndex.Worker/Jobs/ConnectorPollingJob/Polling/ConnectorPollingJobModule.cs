using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Polling;

/// <summary>Registers <see cref="ConnectorPollingJobSource"/>; the host discovers it by assembly scanning (REPO-3).</summary>
public sealed class ConnectorPollingJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddConnectorPollingJob(configuration);
    }
}
