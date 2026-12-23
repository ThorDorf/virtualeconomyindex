using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Connectors.GuildWars2;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.DailySeriesImport;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.GuildWars2;

/// <summary>
/// Imports a year of daily prices and sales of every Guild Wars 2 item of the catalogue, and after that the day that ended,
/// once a day (decision DATA-10). The settings are <c>DailySeriesImport:GuildWars2</c>.
/// </summary>
public sealed class GuildWars2HistoryImportJob(
    DailySeriesImporter importer,
    GuildWars2Client client,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<DailySeriesImportOptions> options) : IBackgroundJob
{
    public string Name => nameof(GuildWars2HistoryImportJob);

    public Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken) =>
        connectorOptions.Get(GuildWars2Client.HistoryClientName).Enabled
            ? importer.RunStepAsync(options.Get(GuildWars2Connector.StaticConnectorName), client.GetDailySeriesAsync, context, cancellationToken)
            : Task.FromResult(JobStepResult.Completed(0, 0, "The source is switched off."));
}
