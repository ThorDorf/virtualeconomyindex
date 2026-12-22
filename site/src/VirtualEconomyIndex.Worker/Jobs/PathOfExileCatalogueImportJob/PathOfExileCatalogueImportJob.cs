using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Ingestion.Connectors.PathOfExile;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.CacheInvalidation;

namespace VirtualEconomyIndex.Worker.Jobs.PathOfExileCatalogueImportJob;

/// <summary>Path of Exile. Everything it does is in <see cref="PathOfExileCatalogueImportJobBase"/>.</summary>
public sealed class PathOfExileCatalogueImportJob(
    VirtualEconomyIndexDbContext database,
    ISlugAllocator slugAllocator,
    ICacheInvalidationEventWriter cacheInvalidationEventWriter,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<PathOfExileCatalogueImportJobOptions> options,
    TimeProvider timeProvider,
    ILogger<PathOfExileCatalogueImportJob> logger)
    : PathOfExileCatalogueImportJobBase(PathOfExileConnector.StaticConnectorName, database, slugAllocator, cacheInvalidationEventWriter, connectorOptions, options, timeProvider, logger)
{
    public override string Name => nameof(PathOfExileCatalogueImportJob);
}
