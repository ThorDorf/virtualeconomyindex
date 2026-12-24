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
/// DATA-10), from where <see cref="HistoryBackcastJob.HistoryBackcastJob"/> takes them. Where the source answers a whole day of every item at
/// once, the days come first, newest first, so that all items have a month of history after a few runs. Every item left without one is requested once, a few per run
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
        if (settings.DaysPerRun > 0 && await ImportDaysAsync(settings, context.DeadlineUtc, results, cancellationToken))
        {
            return JobStepResult.Completed(results.Count, 0, string.Join(" ", results));
        }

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

    /// <summary>Requests whole days. False when there was none left to request, and the items can follow.</summary>
    private async Task<bool> ImportDaysAsync(RuneScapeHistoryImportJobOptions settings, DateTime deadlineUtc, List<string> results, CancellationToken cancellationToken)
    {
        // Yesterday may not be finished at the source yet.
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var (firstDay, lastDay) = (today.AddDays(-settings.MaximumDays), today.AddDays(-2));
        IReadOnlyDictionary<int, int>? variants = null;
        for (var count = 1; count <= settings.DaysPerRun && timeProvider.GetUtcNow().UtcDateTime < deadlineUtc; count++)
        {
            var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
            if (await store.ReadNextDayAsync(gameName, firstDay, lastDay, nowUtc, cancellationToken) is not { } day)
            {
                break;
            }

            variants ??= await store.ReadVariantsAsync(settings.MarketplaceSlug, cancellationToken);
            if (variants.Count == 0)
            {
                results.Add("No item is listed yet.");
                break;
            }

            if (count > 1)
            {
                await Task.Delay(TimeSpan.FromSeconds(settings.SecondsBetweenItems), timeProvider, cancellationToken);
            }

            RuneScapeWikiDailyTrades trades;
            try
            {
                trades = await itemClient.GetDailyTradesOfDayAsync(settings.ConnectorName, day, cancellationToken);
            }
            catch (ConnectorPausedException paused)
            {
                results.Add(string.Create(CultureInfo.InvariantCulture, $"The source is paused until {paused.ResumeAtUtc:O}."));
                break;
            }
            catch (Exception exception) when (exception is HttpRequestException or ExecutionRejectedException or JsonException)
            {
                // The next run takes another day, so that one bad answer does not hold back all others.
                await store.AddFailedDayAsync(gameName, day, nowUtc, cancellationToken);
                LogDayFailed(exception, Name, day);
                results.Add(string.Create(CultureInfo.InvariantCulture, $"Day {day:yyyy-MM-dd}: no usable answer, tried again later."));
                break;
            }

            var importedAtUtc = WholeSecond(nowUtc);
            var rows = trades.Trades
                .Where(trade => variants.ContainsKey(trade.ItemIdentifier))
                .Select(trade => CreateRow(settings.ConnectorName, variants[trade.ItemIdentifier], day, SourcePriceKind.AverageSale, trade.AveragePrice, trade.Volume, importedAtUtc))
                .ToList();
            await writer.UpsertDailyAsync(rows, cancellationToken);
            await store.AddDayAsync(gameName, day, importedAtUtc, cancellationToken);
            LogDayImported(Name, day, rows.Count);
            results.Add(string.Create(CultureInfo.InvariantCulture, $"Day {day:yyyy-MM-dd}: {rows.Count} items."));
        }

        return results.Count > 0;
    }

    private static DateTime WholeSecond(DateTime nowUtc) => new(nowUtc.Ticks - (nowUtc.Ticks % TimeSpan.TicksPerSecond), DateTimeKind.Utc);

    private static SourcePriceDaily CreateRow(string sourceName, int variantIdentifier, DateOnly day, SourcePriceKind priceKind, decimal price, int? volume, DateTime importedAtUtc) => new()
    {
        VariantIdentifier = variantIdentifier,
        SourceName = sourceName,
        PriceDate = day,
        PriceKind = priceKind,
        PriceAmount = price,
        CurrencyCode = SourcePriceDaily.GameCurrencyCode,
        Volume = volume,
        ImportedAtUtc = importedAtUtc,
    };

    /// <summary>Requests one item. The run ends when nothing is left or the source gives no usable answer.</summary>
    private async Task<(string Result, bool CanContinue)> ImportNextAsync(RuneScapeHistoryImportJobOptions settings, CancellationToken cancellationToken)
    {
        if (await store.ReadNextAsync(gameName, settings.ConnectorName, settings.MarketplaceSlug, settings.MaximumItems, ListedItemNames.ReadAsJson(configuration, settings.ListedItemsSection), settings.ImportVersion, timeProvider.GetUtcNow().UtcDateTime, cancellationToken) is not { } next)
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
        var importedAtUtc = WholeSecond(nowUtc);
        var rows = GuidePriceHistory.BeforeTrades(points, guide, firstDay, settings)
            .Concat(points)
            .Where(point => point.Date >= firstDay)
            .Select(point => CreateRow(settings.ConnectorName, next.VariantIdentifier, point.Date, Enum.Parse<SourcePriceKind>(point.PriceKind), point.Price, point.Volume, importedAtUtc))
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

    [LoggerMessage(Level = LogLevel.Information, Message = "{JobName}: {Day}, {ItemCount} items stored.")]
    private partial void LogDayImported(string jobName, DateOnly day, int itemCount);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{JobName}: {Day} had no usable answer.")]
    private partial void LogDayFailed(Exception exception, string jobName, DateOnly day);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{JobName}: item {ItemIdentifier} had no usable answer.")]
    private partial void LogFailed(Exception exception, string jobName, int itemIdentifier);
}
