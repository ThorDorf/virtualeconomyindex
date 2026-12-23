using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Composition.MemoryLimit;

namespace VirtualEconomyIndex.Data.Queries;

public static class QueryInfrastructureServiceCollectionExtensions
{
    /// <summary>
    /// Registers what every read-model query uses: the in-memory <c>HybridCache</c>, <see cref="ICachedQuery"/>,
    /// validated <see cref="FreshnessOptions"/> and <see cref="TimeProvider.System"/> when no time provider is registered.
    /// Safe to call many times.
    /// </summary>
    public static IServiceCollection AddQueryInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        // The cache writes each result as JSON to know its size, and logs an error for one above this limit.
        services.AddHybridCache(options =>
            options.MaximumPayloadBytes = configuration.GetValue("Caching:MaximumQueryResultBytes", options.MaximumPayloadBytes));
        services.AddMemoryLimit(configuration);
        services.TryAddSingleton<ICachedQuery>(serviceProvider => new CachedQuery(
            serviceProvider.GetRequiredService<HybridCache>(),
            configuration,
            serviceProvider.GetRequiredService<MemoryLimiter>()));
        services.TryAddSingleton(TimeProvider.System);

        if (!services.Any(descriptor => descriptor.ServiceType == typeof(IValidateOptions<FreshnessOptions>)))
        {
            services
                .AddOptions<FreshnessOptions>()
                .Bind(configuration.GetSection(FreshnessOptions.SectionName))
                .Validate(
                    options => options.IsValid(),
                    "The Freshness limits must be positive and ascending: AgeingAfterMinutes < StaleAfterMinutes < ExpiredAfterMinutes.")
                .ValidateOnStart();
        }

        return services;
    }
}
