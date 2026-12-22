using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Ingestion.Connectors.PathOfExile;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.CacheInvalidation;

namespace VirtualEconomyIndex.Worker.Jobs.PathOfExileCatalogueImportJob;

/// <summary>Path of Exile 2. Everything it does is in <see cref="PathOfExileCatalogueImportJobBase"/>.</summary>
public sealed class PathOfExile2CatalogueImportJob(
    VirtualEconomyIndexDbContext database,
    ISlugAllocator slugAllocator,
    ICacheInvalidationEventWriter cacheInvalidationEventWriter,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<PathOfExileCatalogueImportJobOptions> options,
    TimeProvider timeProvider,
    ILogger<PathOfExile2CatalogueImportJob> logger)
    : PathOfExileCatalogueImportJobBase(PathOfExile2Connector.StaticConnectorName, database, slugAllocator, cacheInvalidationEventWriter, connectorOptions, options, timeProvider, logger)
{
    public override string Name => nameof(PathOfExile2CatalogueImportJob);
}
