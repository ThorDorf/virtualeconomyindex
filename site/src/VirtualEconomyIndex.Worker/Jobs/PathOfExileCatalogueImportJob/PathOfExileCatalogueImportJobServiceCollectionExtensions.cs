using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Ingestion.Connectors.PathOfExile;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.PathOfExileCatalogueImportJob;

public static class PathOfExileCatalogueImportJobServiceCollectionExtensions
{
    /// <summary>Registers <see cref="PathOfExileCatalogueImportJob"/> and its options.</summary>
    public static IServiceCollection AddPathOfExileCatalogueImportJob(this IServiceCollection services, IConfiguration configuration) =>
        services.AddImportJob<PathOfExileCatalogueImportJob>(configuration, PathOfExileConnector.StaticConnectorName);

    /// <summary>Registers <see cref="PathOfExile2CatalogueImportJob"/> and its options.</summary>
    public static IServiceCollection AddPathOfExile2CatalogueImportJob(this IServiceCollection services, IConfiguration configuration) =>
        services.AddImportJob<PathOfExile2CatalogueImportJob>(configuration, PathOfExile2Connector.StaticConnectorName);

    private static IServiceCollection AddImportJob<TJob>(this IServiceCollection services, IConfiguration configuration, string connectorName)
        where TJob : PathOfExileCatalogueImportJobBase
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<PathOfExileCatalogueImportJobOptions>(connectorName)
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
