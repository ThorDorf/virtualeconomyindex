using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Jobs.DailyRollupJob;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.IndexDailyCloseJob;

public static class IndexDailyCloseJobServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IndexDailyCloseJob"/>, the public <see cref="IndexDailyCloseCalculator"/> (scoped), its store,
    /// <see cref="DailyRollupRecomputer"/> with its writers (without the daily rollup job itself) and the cache invalidation event
    /// writer, and binds <c>Distribution:QualityGate</c> and <c>Indexes</c>. Index definitions register their
    /// <c>IIndexSelectionRule</c> and <c>IIndexDirectValueProvider</c> themselves. The schedule is <c>Jobs:IndexDailyCloseJob</c>.
    /// </summary>
    public static IServiceCollection AddIndexDailyCloseJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<IndexDailyCloseJobOptions>()
            .Bind(configuration.GetSection(IndexDailyCloseJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services
            .AddOptions<IndexDailyCloseWindowOptions>()
            .Bind(configuration.GetSection(IndexDailyCloseWindowOptions.SectionName))
            .Validate(options => options.RetryFromUtc <= options.RetryUntilUtc, "Jobs:IndexDailyCloseJob:RetryFromUtc must not be after RetryUntilUtc.")
            .ValidateOnStart();
        services
            .AddOptions<IndexCalculationJobOptions>()
            .Bind(configuration.GetSection(IndexCalculationJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.AddCacheInvalidationEventWriter();
        services.AddDailyRollupWriter();
        services.TryAddScoped<IReferencePriceDailyWriter, ReferencePriceDailyWriter>();
        services.TryAddScoped<DailyRollupRecomputer>();
        services.TryAddScoped<IIndexDailyCloseStore, IndexDailyCloseStore>();
        services.TryAddScoped<IndexDailyCloseCalculator>();
        services.AddBackgroundJob<IndexDailyCloseJob>();
        return services;
    }
}
