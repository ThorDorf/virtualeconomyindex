using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Ingestion.Connectors.HypixelSkyBlock;
using VirtualEconomyIndex.Worker.Jobs.ListedCatalogueImport;

namespace VirtualEconomyIndex.Worker.Jobs.HypixelSkyBlockCatalogueImportJob;

public static class HypixelSkyBlockCatalogueImportJobServiceCollectionExtensions
{
    /// <summary>Registers <see cref="HypixelSkyBlockCatalogueImportJob"/> and its options.</summary>
    public static IServiceCollection AddHypixelSkyBlockCatalogueImportJob(this IServiceCollection services, IConfiguration configuration) =>
        services.AddListedCatalogueImportJob<HypixelSkyBlockCatalogueImportJob>(configuration, HypixelSkyBlockConnector.StaticConnectorName);
}
