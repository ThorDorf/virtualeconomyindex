using System.Globalization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Connectors.EveSwaggerInterface;
using VirtualEconomyIndex.Ingestion.History.Contract;
using VirtualEconomyIndex.Worker.DailySeriesImport;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.EveOnline;

/// <summary>
/// Imports the daily average price and the units sold in the region of one trade hub (EXP-026, decision DATA-10). They are the price
/// history from before the site's own prices, and the traded value of the index.
/// </summary>
public sealed class EveOnlineHistoryImportJob(
    IEveItemClient itemClient,
    DailySeriesImporter importer,
    IOptionsMonitor<DailySeriesImportOptions> importOptions,
    IOptions<EveOnlineOptions> options,
    TimeProvider timeProvider) : IBackgroundJob
{
    /// <summary>The section <c>DailySeriesImport:EveOnline</c>.</summary>
    internal const string ImportName = "EveOnline";

    public string Name => nameof(EveOnlineHistoryImportJob);

    public Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken) =>
        importer.RunStepAsync(importOptions.Get(ImportName), ReadAsync, context, cancellationToken);

    private async Task<IReadOnlyDictionary<string, IReadOnlyList<SourceDailyPoint>>> ReadAsync(
        IReadOnlyList<string> externalItemIdentifiers, DateOnly firstDay, CancellationToken cancellationToken)
    {
        // One request per item. A batch that is answered quickly waits, to stay below the limit of the source.
        var pause = Task.Delay(TimeSpan.FromSeconds(options.Value.SecondsPerHistoryBatch), timeProvider, cancellationToken);
        var series = await Task.WhenAll(externalItemIdentifiers.Select(async identifier => (
            Identifier: identifier,
            Points: await itemClient.GetDailySeriesAsync(options.Value.HistoryConnectorName, int.Parse(identifier, CultureInfo.InvariantCulture), cancellationToken))));
        await pause;
        return series.ToDictionary(item => item.Identifier, item => item.Points, StringComparer.Ordinal);
    }
}
