using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Ingestion.Connectors.PathOfExile;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Jobs.ListedCatalogueImport;

namespace VirtualEconomyIndex.Worker.Jobs.PathOfExileCatalogueImportJob;

/// <summary>Path of Exile 2. Everything it does is in <see cref="ListedCatalogueImportJobBase{TAttributes}"/>.</summary>
public sealed class PathOfExile2CatalogueImportJob(
    VirtualEconomyIndexDbContext database,
    ISlugAllocator slugAllocator,
    ICacheInvalidationEventWriter cacheInvalidationEventWriter,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<ListedCatalogueImportJobOptions> options,
    TimeProvider timeProvider,
    ILogger<PathOfExile2CatalogueImportJob> logger)
    : ListedCatalogueImportJobBase<PathOfExileItem>(PathOfExile2Connector.StaticConnectorName, database, slugAllocator, cacheInvalidationEventWriter, connectorOptions, options, timeProvider, logger)
{
    public override string Name => nameof(PathOfExile2CatalogueImportJob);

    protected override PathOfExileItem CreateAttributes(string gameIdentifier) => new(gameIdentifier);
}
