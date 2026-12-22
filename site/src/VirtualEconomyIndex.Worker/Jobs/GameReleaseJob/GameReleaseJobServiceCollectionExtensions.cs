using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.GameReleaseJob;

public static class GameReleaseJobServiceCollectionExtensions
{
    /// <summary>Registers <see cref="GameReleaseJob"/> and its options.</summary>
    public static IServiceCollection AddGameReleaseJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<GameReleaseJobOptions>()
            .Bind(configuration.GetSection(GameReleaseJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton(TimeProvider.System);
        services.AddCacheInvalidationEventWriter();
        services.AddBackgroundJob<GameReleaseJob>();
        return services;
    }
}
