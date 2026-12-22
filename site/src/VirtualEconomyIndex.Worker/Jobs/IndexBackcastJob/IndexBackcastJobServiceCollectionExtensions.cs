using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.IndexBackcastJob;

public static class IndexBackcastJobServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IndexBackcastJob"/> with its store and the cache invalidation event writer, and binds
    /// <c>IndexBackcast</c> and the thresholds of <c>Indexes</c>. The schedule is <c>Jobs:IndexBackcastJob</c>.
    /// </summary>
    public static IServiceCollection AddIndexBackcastJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<IndexBackcastJobOptions>()
            .Bind(configuration.GetSection(IndexBackcastJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services
            .AddOptions<IndexCalculationJobOptions>()
            .Bind(configuration.GetSection(IndexCalculationJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton(TimeProvider.System);
        services.AddCacheInvalidationEventWriter();
        services.TryAddScoped<IIndexBackcastStore, IndexBackcastStore>();
        services.AddBackgroundJob<IndexBackcastJob>();
        return services;
    }
}
