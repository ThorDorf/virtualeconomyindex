using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob.Evidence;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;

public static class ReferencePriceJobServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="ReferencePriceJob"/>, its store and the cache invalidation event writer it calls, and binds
    /// <c>ReferencePrice</c> and <c>Caching:MaximumItemTagsPerRun</c>. The schedule is <c>Jobs:ReferencePriceJob</c>. Further steps
    /// register themselves as <see cref="IReferencePriceStep"/> (scoped).
    /// </summary>
    public static IServiceCollection AddReferencePriceJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<ReferencePriceJobOptions>()
            .Bind(configuration.GetSection(ReferencePriceJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services
            .AddOptions<ReferencePriceJobCachingOptions>()
            .Bind(configuration.GetSection(ReferencePriceJobCachingOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.AddCacheInvalidationEventWriter();
        services.AddPriceEvidence(configuration);
        services.TryAddScoped<IReferencePriceStore, ReferencePriceStore>();
        services.AddBackgroundJob<ReferencePriceJob>();
        return services;
    }
}
