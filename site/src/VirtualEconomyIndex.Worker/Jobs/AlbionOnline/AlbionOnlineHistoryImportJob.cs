using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Connectors.AlbionOnlineData;
using VirtualEconomyIndex.Worker.DailySeriesImport;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.AlbionOnline;

/// <summary>
/// Imports the daily average prices and the units sold in all cities (EXP-053, decision DATA-10). They are the price history from
/// before the site's own prices, and the traded value of the index.
/// </summary>
public sealed class AlbionOnlineHistoryImportJob(
    IAlbionOnlineTradeClient tradeClient,
    DailySeriesImporter importer,
    IOptionsMonitor<DailySeriesImportOptions> importOptions) : IBackgroundJob
{
    /// <summary>The section <c>DailySeriesImport:AlbionOnline</c>.</summary>
    internal const string ImportName = "AlbionOnline";

    public string Name => nameof(AlbionOnlineHistoryImportJob);

    public Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken) =>
        importer.RunStepAsync(importOptions.Get(ImportName), tradeClient.GetDailySeriesAsync, context, cancellationToken);
}
