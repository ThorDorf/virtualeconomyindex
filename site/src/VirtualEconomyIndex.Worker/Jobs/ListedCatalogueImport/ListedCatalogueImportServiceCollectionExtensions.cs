using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.ListedCatalogueImport;

public static class ListedCatalogueImportServiceCollectionExtensions
{
    /// <summary>Registers a job that derives from <see cref="ListedCatalogueImportJobBase{TAttributes}"/> and its options from <c>CatalogueImport:&lt;connectorName&gt;</c>.</summary>
    public static IServiceCollection AddListedCatalogueImportJob<TJob>(this IServiceCollection services, IConfiguration configuration, string connectorName)
        where TJob : class, IBackgroundJob
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<ListedCatalogueImportJobOptions>(connectorName)
            .Bind(configuration.GetSection($"CatalogueImport:{connectorName}"))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton(TimeProvider.System);
        services.AddSlugAllocator();
        services.AddCacheInvalidationEventWriter();
        services.AddBackgroundJob<TJob>();
        return services;
    }
}
