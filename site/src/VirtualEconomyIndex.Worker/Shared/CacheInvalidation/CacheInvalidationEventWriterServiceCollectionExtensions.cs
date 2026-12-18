using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Worker.CacheInvalidation;

public static class CacheInvalidationEventWriterServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="ICacheInvalidationEventWriter"/> as scoped. It needs the singleton <c>MySqlDataSource</c> that
    /// <c>AddDatabase</c> registers.
    /// </summary>
    public static IServiceCollection AddCacheInvalidationEventWriter(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<ICacheInvalidationEventWriter, CacheInvalidationEventWriter>();
        return services;
    }
}
