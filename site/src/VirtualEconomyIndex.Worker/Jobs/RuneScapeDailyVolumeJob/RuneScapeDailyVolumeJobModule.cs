using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.RuneScapeDailyVolumeJob;

/// <summary>Registers <see cref="RuneScapeDailyVolumeJob"/>; found by assembly scanning.</summary>
public sealed class RuneScapeDailyVolumeJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddRuneScapeDailyVolumeJob(configuration);
    }
}
