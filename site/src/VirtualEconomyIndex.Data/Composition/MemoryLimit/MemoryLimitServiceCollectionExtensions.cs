using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition.Jobs;

namespace VirtualEconomyIndex.Data.Composition.MemoryLimit;

public static class MemoryLimitServiceCollectionExtensions
{
    /// <summary>Registers the <see cref="MemoryLimiter"/>, also as an <see cref="IJobStepCompletedHandler"/>. Safe to call many times.</summary>
    public static IServiceCollection AddMemoryLimit(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        if (services.Any(descriptor => descriptor.ServiceType == typeof(MemoryLimiter)))
        {
            return services;
        }

        services
            .AddOptions<MemoryLimitOptions>()
            .Bind(configuration.GetSection(MemoryLimitOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddLogging();
        services.AddMemoryCache();
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<IManagedHeap, ManagedHeap>();
        services.AddSingleton<MemoryLimiter>();
        services.AddSingleton<IJobStepCompletedHandler>(serviceProvider => serviceProvider.GetRequiredService<MemoryLimiter>());
        return services;
    }
}
