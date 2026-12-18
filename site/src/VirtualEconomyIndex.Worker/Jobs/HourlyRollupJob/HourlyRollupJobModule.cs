using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.HourlyRollupJob;

/// <summary>Registers <see cref="HourlyRollupJob"/>; the host discovers it by assembly scanning (REPO-3).</summary>
public sealed class HourlyRollupJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddHourlyRollupJob(configuration);
    }
}
