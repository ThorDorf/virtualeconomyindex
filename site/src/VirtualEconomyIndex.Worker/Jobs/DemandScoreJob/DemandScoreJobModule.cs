using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.DemandScoreJob;

/// <summary>Registers <see cref="DemandScoreJob"/>; the host discovers it by assembly scanning (REPO-3).</summary>
public sealed class DemandScoreJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddDemandScoreJob(configuration);
    }
}
