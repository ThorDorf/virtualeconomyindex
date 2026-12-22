using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.PathOfExileCatalogueImportJob;

public static class PathOfExileCatalogueImportJobServiceCollectionExtensions
{
    /// <summary>Registers <see cref="PathOfExileCatalogueImportJob"/> and its options.</summary>
    public static IServiceCollection AddPathOfExileCatalogueImportJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<PathOfExileCatalogueImportJobOptions>()
            .Bind(configuration.GetSection(PathOfExileCatalogueImportJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton(TimeProvider.System);
        services.AddSlugAllocator();
        services.AddCacheInvalidationEventWriter();
        services.AddBackgroundJob<PathOfExileCatalogueImportJob>();
        return services;
    }
}
