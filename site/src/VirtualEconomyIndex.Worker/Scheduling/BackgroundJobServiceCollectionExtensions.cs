using Microsoft.Extensions.DependencyInjection;

namespace VirtualEconomyIndex.Worker.Scheduling;

/// <summary>
/// The methods every job module calls to register its job (architecture section 2.3). Jobs are scoped: the runner
/// resolves each step in a new dependency-injection scope (architecture section 4.1).
/// </summary>
public static class BackgroundJobServiceCollectionExtensions
{
    /// <summary>
    /// Registers <typeparamref name="TJob"/> as a scoped service and as an <see cref="IBackgroundJob"/> that resolves to it.
    /// A second registration of the same type is ignored.
    /// </summary>
    public static IServiceCollection AddBackgroundJob<TJob>(this IServiceCollection services)
        where TJob : class, IBackgroundJob
    {
        return AddScopedAs<TJob, IBackgroundJob>(services);
    }

    /// <summary>
    /// Registers <typeparamref name="TSource"/> as a scoped service and as an <see cref="IBackgroundJobSource"/> that
    /// resolves to it. A second registration of the same type is ignored.
    /// </summary>
    public static IServiceCollection AddBackgroundJobSource<TSource>(this IServiceCollection services)
        where TSource : class, IBackgroundJobSource
    {
        return AddScopedAs<TSource, IBackgroundJobSource>(services);
    }

    private static IServiceCollection AddScopedAs<TImplementation, TService>(IServiceCollection services)
        where TImplementation : class, TService
        where TService : class
    {
        ArgumentNullException.ThrowIfNull(services);

        if (services.Any(descriptor => descriptor.ServiceType == typeof(TImplementation)))
        {
            return services;
        }

        services.AddScoped<TImplementation>();
        services.AddScoped<TService>(serviceProvider => serviceProvider.GetRequiredService<TImplementation>());
        return services;
    }
}
