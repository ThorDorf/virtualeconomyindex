using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.IndexDailyCloseJob;

/// <summary>Registers <see cref="IndexDailyCloseJob"/>; the host discovers it by assembly scanning (REPO-3).</summary>
public sealed class IndexDailyCloseJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddIndexDailyCloseJob(configuration);
    }
}
