using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Ingestion.Connectors.PathOfExile;
using VirtualEconomyIndex.Worker.Jobs.ListedCatalogueImport;

namespace VirtualEconomyIndex.Worker.Jobs.PathOfExileCatalogueImportJob;

public static class PathOfExileCatalogueImportJobServiceCollectionExtensions
{
    /// <summary>Registers <see cref="PathOfExileCatalogueImportJob"/> and its options.</summary>
    public static IServiceCollection AddPathOfExileCatalogueImportJob(this IServiceCollection services, IConfiguration configuration) =>
        services.AddListedCatalogueImportJob<PathOfExileCatalogueImportJob>(configuration, PathOfExileConnector.StaticConnectorName);

    /// <summary>Registers <see cref="PathOfExile2CatalogueImportJob"/> and its options.</summary>
    public static IServiceCollection AddPathOfExile2CatalogueImportJob(this IServiceCollection services, IConfiguration configuration) =>
        services.AddListedCatalogueImportJob<PathOfExile2CatalogueImportJob>(configuration, PathOfExile2Connector.StaticConnectorName);
}
