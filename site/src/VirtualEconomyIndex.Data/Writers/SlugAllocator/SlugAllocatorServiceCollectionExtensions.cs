using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Data.Writers;

public static class SlugAllocatorServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="ISlugAllocator"/> (scoped, because it uses the scoped database context) and
    /// <see cref="TimeProvider.System"/> when no time provider is registered. Safe to call many times.
    /// </summary>
    public static IServiceCollection AddSlugAllocator(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<ISlugAllocator, SlugAllocator>();
        return services;
    }
}
