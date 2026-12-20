using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Jobs.DailyRollupJob;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.IndexDailyCloseJob;

public static class IndexDailyCloseJobServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IndexDailyCloseJob"/>, the public <see cref="IndexDailyCloseCalculator"/> (scoped), its store, the
    /// <see cref="DailyRollupRecomputer"/> it calls and the cache invalidation event writer, and binds <c>Distribution:QualityGate</c>,
    /// <c>Freshness:StaleAfterMinutes</c> and <c>Indexes</c>. The schedule is <c>Jobs:IndexDailyCloseJob</c>. Index definitions register
    /// their <see cref="IIndexSelectionRule"/> and <see cref="IIndexDirectValueProvider"/> themselves.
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
            .AddOptions<IndexDailyCloseFreshnessOptions>()
            .Bind(configuration.GetSection(IndexDailyCloseFreshnessOptions.SectionName))
            .ValidateDataAnnotations()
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
        services.TryAddScoped(provider => new IndexDailyCloseCalculator(
            provider.GetRequiredService<IIndexDailyCloseStore>(),
            provider.GetRequiredService<DailyRollupRecomputer>(),
            provider.GetServices<IIndexSelectionRule>(),
            provider.GetServices<IIndexDirectValueProvider>(),
            provider.GetRequiredService<ICacheInvalidationEventWriter>(),
            provider.GetRequiredService<IConfiguration>(),
            provider.GetRequiredService<IOptions<IndexCalculationJobOptions>>(),
            provider.GetRequiredService<IOptions<IndexDailyCloseJobOptions>>(),
            provider.GetRequiredService<IOptions<IndexDailyCloseFreshnessOptions>>(),
            provider.GetRequiredService<ILogger<IndexDailyCloseCalculator>>()));
        services.AddBackgroundJob<IndexDailyCloseJob>();
        return services;
    }
}
