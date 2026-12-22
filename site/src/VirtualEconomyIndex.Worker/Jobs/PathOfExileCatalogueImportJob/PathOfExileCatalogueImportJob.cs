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

/// <summary>Path of Exile. Everything it does is in <see cref="ListedCatalogueImportJobBase{TAttributes}"/>.</summary>
public sealed class PathOfExileCatalogueImportJob(
    VirtualEconomyIndexDbContext database,
    ISlugAllocator slugAllocator,
    ICacheInvalidationEventWriter cacheInvalidationEventWriter,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<ListedCatalogueImportJobOptions> options,
    TimeProvider timeProvider,
    ILogger<PathOfExileCatalogueImportJob> logger)
    : ListedCatalogueImportJobBase<PathOfExileItem>(PathOfExileConnector.StaticConnectorName, database, slugAllocator, cacheInvalidationEventWriter, connectorOptions, options, timeProvider, logger)
{
    public override string Name => nameof(PathOfExileCatalogueImportJob);

    protected override PathOfExileItem CreateAttributes(string gameIdentifier) => new(gameIdentifier);
}
