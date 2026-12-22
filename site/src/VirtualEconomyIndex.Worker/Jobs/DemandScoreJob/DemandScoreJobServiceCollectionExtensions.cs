using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.DemandScoreJob;

public static class DemandScoreJobServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="DemandScoreJob"/> and binds <c>DemandScore</c>, validated at start (the four weights add up to 1).
    /// The schedule is <c>Jobs:DemandScoreJob</c>.
    /// </summary>
    public static IServiceCollection AddDemandScoreJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<DemandScoreJobOptions>()
            .Bind(configuration.GetSection(DemandScoreJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<IDemandScoreStore, DemandScoreStore>();
        services.AddBackgroundJob<DemandScoreJob>();
        return services;
    }
}
