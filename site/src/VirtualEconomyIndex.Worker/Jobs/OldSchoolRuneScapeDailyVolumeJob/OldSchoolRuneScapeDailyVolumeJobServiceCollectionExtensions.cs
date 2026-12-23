using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.OldSchoolRuneScapeDailyVolumeJob;

public static class OldSchoolRuneScapeDailyVolumeJobServiceCollectionExtensions
{
    /// <summary>Registers <see cref="OldSchoolRuneScapeDailyVolumeJob"/> and its options.</summary>
    public static IServiceCollection AddOldSchoolRuneScapeDailyVolumeJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<OldSchoolRuneScapeDailyVolumeJobOptions>()
            .Bind(configuration.GetSection(OldSchoolRuneScapeDailyVolumeJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton(TimeProvider.System);
        services.AddBackgroundJob<OldSchoolRuneScapeDailyVolumeJob>();
        return services;
    }
}
