using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Ingestion.Connectors.HypixelSkyBlock;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Jobs.ListedCatalogueImport;

namespace VirtualEconomyIndex.Worker.Jobs.HypixelSkyBlockCatalogueImportJob;

/// <summary>Hypixel SkyBlock. Everything it does is in <see cref="ListedCatalogueImportJobBase{TAttributes}"/>.</summary>
public sealed class HypixelSkyBlockCatalogueImportJob(
    VirtualEconomyIndexDbContext database,
    ISlugAllocator slugAllocator,
    ICacheInvalidationEventWriter cacheInvalidationEventWriter,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<ListedCatalogueImportJobOptions> options,
    TimeProvider timeProvider,
    ILogger<HypixelSkyBlockCatalogueImportJob> logger)
    : ListedCatalogueImportJobBase<HypixelSkyBlockItem>(HypixelSkyBlockConnector.StaticConnectorName, database, slugAllocator, cacheInvalidationEventWriter, connectorOptions, options, timeProvider, logger)
{
    public override string Name => nameof(HypixelSkyBlockCatalogueImportJob);

    protected override HypixelSkyBlockItem CreateAttributes(string gameIdentifier) => new(gameIdentifier);
}
