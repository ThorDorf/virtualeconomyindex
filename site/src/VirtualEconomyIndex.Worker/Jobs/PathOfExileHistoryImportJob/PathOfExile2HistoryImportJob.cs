using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Ingestion.Connectors.PathOfExile;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Worker.Jobs.PathOfExileHistoryImportJob;

/// <summary>Path of Exile 2. Everything it does is in <see cref="PathOfExileHistoryImportJobBase"/>.</summary>
public sealed class PathOfExile2HistoryImportJob(
    VirtualEconomyIndexDbContext database,
    IPathOfExileExchangeClient client,
    ISourceHistoryWriter writer,
    PathOfExileGraphs graphs,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<PathOfExileOptions> pathOfExileOptions,
    IOptionsMonitor<PathOfExileHistoryImportJobOptions> options,
    TimeProvider timeProvider,
    ILogger<PathOfExile2HistoryImportJob> logger)
    : PathOfExileHistoryImportJobBase(PathOfExile2Connector.StaticConnectorName, database, client, writer, graphs, connectorOptions, pathOfExileOptions, options, timeProvider, logger)
{
    public override string Name => nameof(PathOfExile2HistoryImportJob);
}
