using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Domain.SourceHistory;
using VirtualEconomyIndex.Ingestion.Connectors.RuneScapeWiki;
using VirtualEconomyIndex.Ingestion.History.Contract;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.Jobs.RuneScape;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.RuneScapeHistoryImportJob;

/// <summary>
/// Imports the published daily prices of the most traded items of a RuneScape game into <c>source_price_daily</c> (decision
/// DATA-10), from where <see cref="HistoryBackcastJob.HistoryBackcastJob"/> takes them. Every item is requested once, a few per run
/// with a pause between them: the source sets no limit but asks not to be loaded (<c>docs/expansion/sources/runescape-wiki.md</c>).
/// </summary>
public sealed partial class RuneScapeHistoryImportJob(
    string gameName,
    IRuneScapeWikiItemClient itemClient,
    RuneScapeHistoryImportStore store,
    ISourceHistoryWriter writer,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<RuneScapeHistoryImportJobOptions> options,
    IConfiguration configuration,
    TimeProvider timeProvider,
    ILogger<RuneScapeHistoryImportJob> logger) : IBackgroundJob
{
    public string Name => gameName + "HistoryImportJob";

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var settings = options.Get(gameName);
        if (!connectorOptions.Get(settings.ConnectorName).Enabled)
        {
            return JobStepResult.Completed(0, 0, "The connector is switched off.");
        }

        var results = new List<string>();
        for (var count = 1; count <= settings.ItemsPerRun && timeProvider.GetUtcNow().UtcDateTime < context.DeadlineUtc; count++)
        {
            if (count > 1)
            {
                await Task.Delay(TimeSpan.FromSeconds(settings.SecondsBetweenItems), timeProvider, cancellationToken);
            }

            var (result, canContinue) = await ImportNextAsync(settings, cancellationToken);
            results.Add(result);
            if (!canContinue)
            {
                break;
            }
        }

        return JobStepResult.Completed(results.Count, 0, string.Join(" ", results));
    }

    /// <summary>Requests one item. The run ends when nothing is left or the source gives no usable answer.</summary>
    private async Task<(string Result, bool CanContinue)> ImportNextAsync(RuneScapeHistoryImportJobOptions settings, CancellationToken cancellationToken)
    {
        if (await store.ReadNextAsync(gameName, settings.ConnectorName, settings.MarketplaceSlug, settings.MaximumItems, ListedItemNames.ReadAsJson(configuration, settings.ListedItemsSection), settings.ImportedAgainBeforeUtc?.UtcDateTime, timeProvider.GetUtcNow().UtcDateTime, cancellationToken) is not { } next)
        {
            return ("Every item has its history, or no item has a price yet.", false);
        }

        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        IReadOnlyList<SourceDailyPoint> points;
        IReadOnlyList<SourceDailyPoint> guide;
        try
        {
            points = await itemClient.GetDailySeriesAsync(settings.ConnectorName, next.ItemIdentifier, cancellationToken);
            guide = points.Count > 0 ? await GetGuideSeriesAsync(settings.ConnectorName, next.ItemIdentifier, cancellationToken) : [];
        }
        catch (ConnectorPausedException paused)
        {
            return (string.Create(CultureInfo.InvariantCulture, $"The source is paused until {paused.ResumeAtUtc:O}."), false);
        }
        catch (HttpRequestException exception) when (exception.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.BadRequest)
        {
            points = [];
            guide = [];
        }
        catch (Exception exception) when (exception is HttpRequestException or ExecutionRejectedException or JsonException)
        {
            // The next run takes another item, so that one bad answer does not hold back all others.
            await store.AddFailedAsync(gameName, next.VariantIdentifier, nowUtc, cancellationToken);
            LogFailed(exception, Name, next.ItemIdentifier);
            return (string.Create(CultureInfo.InvariantCulture, $"Item {next.ItemIdentifier}: no usable answer, tried again later."), false);
        }

        var firstDay = DateOnly.FromDateTime(nowUtc).AddDays(-settings.MaximumDays);
        var importedAtUtc = new DateTime(nowUtc.Ticks - (nowUtc.Ticks % TimeSpan.TicksPerSecond), DateTimeKind.Utc);
        var rows = GuidePriceHistory.BeforeTrades(points, guide, firstDay, settings)
            .Concat(points)
            .Where(point => point.Date >= firstDay)
            .Select(point => new SourcePriceDaily
            {
                VariantIdentifier = next.VariantIdentifier,
                SourceName = settings.ConnectorName,
                PriceDate = point.Date,
                PriceKind = Enum.Parse<SourcePriceKind>(point.PriceKind),
                PriceAmount = point.Price,
                CurrencyCode = SourcePriceDaily.GameCurrencyCode,
                Volume = point.Volume,
                ImportedAtUtc = importedAtUtc,
            })
            .ToList();
        if (rows.Count == 0)
        {
            await store.AddWithoutHistoryAsync(gameName, next.VariantIdentifier, importedAtUtc, cancellationToken);
        }

        await writer.UpsertDailyAsync(rows, cancellationToken);
        LogImported(Name, next.ItemIdentifier, rows.Count);
        return (string.Create(CultureInfo.InvariantCulture, $"Item {next.ItemIdentifier}: {rows.Count} days."), true);
    }

    /// <summary>An item without a guide price keeps its trades.</summary>
    private async Task<IReadOnlyList<SourceDailyPoint>> GetGuideSeriesAsync(string connectorName, int itemIdentifier, CancellationToken cancellationToken)
    {
        try
        {
            return await itemClient.GetGuideSeriesAsync(connectorName, itemIdentifier, cancellationToken);
        }
        catch (HttpRequestException exception) when (exception.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.BadRequest)
        {
            return [];
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "{JobName}: item {ItemIdentifier}, {DayCount} days stored.")]
    private partial void LogImported(string jobName, int itemIdentifier, int dayCount);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{JobName}: item {ItemIdentifier} had no usable answer.")]
    private partial void LogFailed(Exception exception, string jobName, int itemIdentifier);
}
