using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.GameUpdateMonitorJob;

/// <summary>Registers <see cref="GameUpdateMonitorJob"/>; found by assembly scanning.</summary>
public sealed class GameUpdateMonitorJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddGameUpdateMonitorJob(configuration);
    }
}
