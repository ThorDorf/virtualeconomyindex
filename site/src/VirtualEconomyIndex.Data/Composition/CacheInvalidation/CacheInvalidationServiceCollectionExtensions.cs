using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition.Jobs;

namespace VirtualEconomyIndex.Data.Composition.CacheInvalidation;

public static class CacheInvalidationServiceCollectionExtensions
{
    /// <summary>
    /// Binds and validates <see cref="CacheInvalidationOptions"/>, registers the scoped
    /// <see cref="ICacheInvalidationEventReader"/> and the in-memory <c>HybridCache</c>, and, only when
    /// <see cref="CacheInvalidationOptions.Enabled"/> is true, registers the singleton
    /// <see cref="CacheInvalidationListener"/> as an <see cref="IJobStepCompletedHandler"/>. Safe to call many times.
    /// </summary>
    public static IServiceCollection AddCacheInvalidation(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var section = configuration.GetSection(CacheInvalidationOptions.SectionName);
        services
            .AddOptions<CacheInvalidationOptions>()
            .Bind(section)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddScoped<ICacheInvalidationEventReader, CacheInvalidationEventReader>();

        var options = section.Get<CacheInvalidationOptions>() ?? new CacheInvalidationOptions();
        if (!options.Enabled)
        {
            return services;
        }

        services.AddHybridCache();
        services.TryAddSingleton<CacheInvalidationListener>();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IJobStepCompletedHandler, CacheInvalidationListener>(
            serviceProvider => serviceProvider.GetRequiredService<CacheInvalidationListener>()));
        return services;
    }
}
