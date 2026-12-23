using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.WaxpeerCatalogueImportJob;

public static class WaxpeerCatalogueImportJobServiceCollectionExtensions
{
    /// <summary>Registers <see cref="WaxpeerCatalogueImportJob"/> and its options. The item client registers itself with the connector.</summary>
    public static IServiceCollection AddWaxpeerCatalogueImportJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<WaxpeerCatalogueImportJobOptions>()
            .Bind(configuration.GetSection(WaxpeerCatalogueImportJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton(TimeProvider.System);
        services.AddSlugAllocator();
        services.AddCacheInvalidationEventWriter();
        services.AddBackgroundJob<WaxpeerCatalogueImportJob>();
        return services;
    }
}
