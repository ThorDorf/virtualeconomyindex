using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Domain.SourceHistory;
using VirtualEconomyIndex.Ingestion.Connectors.RuneScapeWiki;
using VirtualEconomyIndex.Ingestion.History.Contract;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.OldSchoolRuneScapeHistoryImportJob;

/// <summary>
/// Imports the published daily prices of the most traded Old School RuneScape items into <c>source_price_daily</c> (decision
/// DATA-10), from where <see cref="HistoryBackcastJob.HistoryBackcastJob"/> takes them. One item per run and each item once: that
/// is the request rate the source was told (<c>docs/expansion/sources/runescape-wiki.md</c>), so 288 items a day at a run every 5 minutes.
/// </summary>
public sealed partial class OldSchoolRuneScapeHistoryImportJob(
    IRuneScapeWikiItemClient itemClient,
    OldSchoolRuneScapeHistoryImportStore store,
    ISourceHistoryWriter writer,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptions<OldSchoolRuneScapeHistoryImportJobOptions> options,
    TimeProvider timeProvider,
    ILogger<OldSchoolRuneScapeHistoryImportJob> logger) : IBackgroundJob
{
    public string Name => nameof(OldSchoolRuneScapeHistoryImportJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var settings = options.Value;
        if (!connectorOptions.Get(RuneScapeWikiConnector.StaticConnectorName).Enabled)
        {
            return JobStepResult.Completed(0, 0, "The connector is switched off.");
        }

        if (await store.ReadNextAsync(settings.MarketplaceSlug, settings.MaximumItems, timeProvider.GetUtcNow().UtcDateTime, cancellationToken) is not { } next)
        {
            return JobStepResult.Completed(0, 0, "Every item has its history, or no item has a price yet.");
        }

        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        IReadOnlyList<SourceDailyPoint> points;
        try
        {
            points = await itemClient.GetDailySeriesAsync(next.ItemIdentifier, cancellationToken);
        }
        catch (ConnectorPausedException paused)
        {
            return JobStepResult.Completed(0, 1, string.Create(CultureInfo.InvariantCulture, $"The source is paused until {paused.ResumeAtUtc:O}."));
        }
        catch (HttpRequestException exception) when (exception.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.BadRequest)
        {
            points = [];
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException)
        {
            // The next run takes another item, so that one bad answer does not hold back all others.
            await store.AddFailedAsync(next.VariantIdentifier, nowUtc, cancellationToken);
            LogFailed(exception, Name, next.ItemIdentifier);
            return JobStepResult.Completed(0, 1, string.Create(CultureInfo.InvariantCulture, $"Item {next.ItemIdentifier}: no usable answer, tried again later."));
        }

        var firstDay = DateOnly.FromDateTime(nowUtc).AddDays(-settings.MaximumDays);
        var importedAtUtc = new DateTime(nowUtc.Ticks - (nowUtc.Ticks % TimeSpan.TicksPerSecond), DateTimeKind.Utc);
        var rows = points
            .Where(point => point.Date >= firstDay)
            .Select(point => new SourcePriceDaily
            {
                VariantIdentifier = next.VariantIdentifier,
                SourceName = RuneScapeWikiConnector.StaticConnectorName,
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
            await store.AddWithoutHistoryAsync(next.VariantIdentifier, importedAtUtc, cancellationToken);
        }

        await writer.UpsertDailyAsync(rows, cancellationToken);
        LogImported(Name, next.ItemIdentifier, rows.Count);
        return JobStepResult.Completed(1, 0, string.Create(CultureInfo.InvariantCulture, $"Item {next.ItemIdentifier}: {rows.Count} days."));
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "{JobName}: item {ItemIdentifier}, {DayCount} days stored.")]
    private partial void LogImported(string jobName, int itemIdentifier, int dayCount);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{JobName}: item {ItemIdentifier} had no usable answer.")]
    private partial void LogFailed(Exception exception, string jobName, int itemIdentifier);
}
