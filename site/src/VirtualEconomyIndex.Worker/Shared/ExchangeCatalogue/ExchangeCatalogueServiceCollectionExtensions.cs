using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Worker.CacheInvalidation;

namespace VirtualEconomyIndex.Worker.ExchangeCatalogue;

public static class ExchangeCatalogueServiceCollectionExtensions
{
    /// <summary>Registers <see cref="ExchangeCatalogueWriter"/> and what it needs. Every catalogue import that uses it calls this.</summary>
    public static IServiceCollection AddExchangeCatalogueWriter(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSlugAllocator();
        services.AddCacheInvalidationEventWriter();
        services.TryAddScoped<ExchangeCatalogueWriter>();
        return services;
    }
}
