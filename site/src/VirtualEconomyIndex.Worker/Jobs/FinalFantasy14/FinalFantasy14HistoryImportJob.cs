using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Connectors.Universalis;
using VirtualEconomyIndex.Ingestion.History.Contract;
using VirtualEconomyIndex.Worker.DailySeriesImport;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.FinalFantasy14;

/// <summary>
/// Imports the sales of one data centre as daily median prices and units sold (EXP-031, decision DATA-10). They are the price
/// history from before the site's own prices, and the traded value of the index.
/// </summary>
public sealed class FinalFantasy14HistoryImportJob(
    IUniversalisItemClient itemClient,
    DailySeriesImporter importer,
    IOptionsMonitor<DailySeriesImportOptions> importOptions,
    IOptions<FinalFantasy14Options> options,
    TimeProvider timeProvider) : IBackgroundJob
{
    /// <summary>The section <c>DailySeriesImport:FinalFantasy14</c>.</summary>
    internal const string ImportName = "FinalFantasy14";

    public string Name => nameof(FinalFantasy14HistoryImportJob);

    public Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken) =>
        importer.RunStepAsync(importOptions.Get(ImportName), ReadAsync, context, cancellationToken);

    private async Task<IReadOnlyDictionary<string, IReadOnlyList<SourceDailyPoint>>> ReadAsync(
        IReadOnlyList<string> externalItemIdentifiers, DateOnly firstDay, CancellationToken cancellationToken)
    {
        var items = externalItemIdentifiers
            .Select(identifier => UniversalisItemKey.TryParse(identifier, out var key) ? key.ItemIdentifier : (int?)null)
            .OfType<int>()
            .Distinct()
            .ToList();
        var days = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime).DayNumber - firstDay.DayNumber + 1;
        var sales = await itemClient.GetDailySalesAsync(options.Value.HistoryConnectorName, items, days, cancellationToken);
        return sales.ToDictionary(entry => entry.Key.ToString(), entry => entry.Value, StringComparer.Ordinal);
    }
}
