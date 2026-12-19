using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.DailyRollupJob;

/// <summary>Registers <see cref="DailyRollupJob"/>; the host discovers it by assembly scanning (REPO-3).</summary>
public sealed class DailyRollupJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddDailyRollupJob(configuration);
    }
}
