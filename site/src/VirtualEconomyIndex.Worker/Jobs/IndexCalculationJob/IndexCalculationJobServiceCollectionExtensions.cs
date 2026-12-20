using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob;

public static class IndexCalculationJobServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IndexCalculationJob"/>, the public <see cref="IIndexCalculationRunner"/> (scoped), its store and the cache
    /// invalidation event writer, and binds <c>Indexes</c>. The schedule is <c>Jobs:IndexCalculationJob</c>. Index definitions
    /// register their <see cref="IIndexDirectValueProvider"/> and <see cref="IIndexSelectionRule"/> themselves (scoped). The runner
    /// reads <c>Indexes:Definitions</c> from <see cref="IConfiguration"/>, which the host registers.
    /// </summary>
    public static IServiceCollection AddIndexCalculationJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<IndexCalculationJobOptions>()
            .Bind(configuration.GetSection(IndexCalculationJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.AddCacheInvalidationEventWriter();
        services.TryAddScoped<IIndexCalculationStore, IndexCalculationStore>();
        services.TryAddScoped<IIndexCalculationRunner>(provider => new IndexCalculationRunner(
            provider.GetRequiredService<IIndexCalculationStore>(),
            provider.GetServices<IIndexDirectValueProvider>(),
            provider.GetRequiredService<ICacheInvalidationEventWriter>(),
            provider.GetRequiredService<IConfiguration>(),
            provider.GetRequiredService<IOptions<IndexCalculationJobOptions>>(),
            provider.GetRequiredService<ILogger<IndexCalculationRunner>>()));
        services.AddBackgroundJob<IndexCalculationJob>();
        return services;
    }
}
