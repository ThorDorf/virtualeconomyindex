using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.DataQualityMonitorJob;

/// <summary>Registers <see cref="DataQualityMonitorJob"/>; the host discovers it by assembly scanning (REPO-3).</summary>
public sealed class DataQualityMonitorJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddDataQualityMonitorJob(configuration);
    }
}
