using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.GameUpdateMonitorJob;

public static class GameUpdateMonitorJobServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="GameUpdateMonitorJob"/>, its store and its options. The news feed and the index calculation are
    /// registered by their own modules.
    /// </summary>
    public static IServiceCollection AddGameUpdateMonitorJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<GameUpdateMonitorJobOptions>()
            .Bind(configuration.GetSection(GameUpdateMonitorJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton(TimeProvider.System);
        services.AddSlugAllocator();
        services.TryAddScoped<GameUpdateMonitorStore>();
        services.AddBackgroundJob<GameUpdateMonitorJob>();
        return services;
    }
}
