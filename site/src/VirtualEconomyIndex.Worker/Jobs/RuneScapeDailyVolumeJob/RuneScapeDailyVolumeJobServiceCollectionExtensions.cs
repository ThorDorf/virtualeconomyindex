using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Worker.Jobs.RuneScape;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.RuneScapeDailyVolumeJob;

public static class RuneScapeDailyVolumeJobServiceCollectionExtensions
{
    /// <summary>Registers one <see cref="RuneScapeDailyVolumeJob"/> per game and their options.</summary>
    public static IServiceCollection AddRuneScapeDailyVolumeJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        foreach (var gameName in RuneScapeGames.Names)
        {
            services
                .AddOptions<RuneScapeDailyVolumeJobOptions>(gameName)
                .Bind(configuration.GetSection($"{RuneScapeDailyVolumeJobOptions.SectionName}:{gameName}"))
                .ValidateDataAnnotations()
                .ValidateOnStart();
        }

        services.TryAddSingleton(TimeProvider.System);
        services.AddBackgroundJobSource<RuneScapeJobSource<RuneScapeDailyVolumeJob>>();
        return services;
    }
}
