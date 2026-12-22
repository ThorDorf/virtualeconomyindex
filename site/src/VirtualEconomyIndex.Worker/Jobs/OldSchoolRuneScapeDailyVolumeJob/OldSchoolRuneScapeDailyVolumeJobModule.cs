using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.OldSchoolRuneScapeDailyVolumeJob;

/// <summary>Registers <see cref="OldSchoolRuneScapeDailyVolumeJob"/>; found by assembly scanning.</summary>
public sealed class OldSchoolRuneScapeDailyVolumeJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddOldSchoolRuneScapeDailyVolumeJob(configuration);
    }
}
