using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Domain.SourceHistory;
using VirtualEconomyIndex.Ingestion.Connectors.TcgCsv;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.PokemonCardsHistoryImportJob;

/// <summary>
/// Imports the market prices of the last year from the daily archive of TCGCSV into <c>source_price_daily</c> (decision DATA-10),
/// from where <see cref="HistoryBackcastJob.HistoryBackcastJob"/> takes them. It goes from the oldest day to
/// yesterday, because the backcast looks at the newest imported day to see that a series has grown. The source asks that no day
/// is downloaded twice, so the progress is kept after every day.
/// </summary>
public sealed partial class PokemonCardsHistoryImportJob(
    ITcgCsvArchiveClient archiveClient,
    PokemonCardsHistoryImportStore store,
    ISourceHistoryWriter writer,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptions<PokemonCardsHistoryImportJobOptions> options,
    TimeProvider timeProvider,
    ILogger<PokemonCardsHistoryImportJob> logger) : IBackgroundJob
{
    private const string CurrencyCode = "USD";

    public string Name => nameof(PokemonCardsHistoryImportJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var settings = options.Value;
        if (!connectorOptions.Get(TcgCsvConnector.StaticConnectorName).Enabled)
        {
            return JobStepResult.Completed(0, 0, "The connector is switched off.");
        }

        var yesterday = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime).AddDays(-1);
        var progress = await store.ReadProgressAsync(cancellationToken) ?? new HistoryImportProgress(yesterday.AddDays(1 - settings.MaximumDays), yesterday, 0);
        if (progress.NextDay > progress.LastDay)
        {
            return JobStepResult.Completed(0, 0, "Every day is imported.");
        }

        if (progress.RefusedUntilUtc > timeProvider.GetUtcNow().UtcDateTime)
        {
            return JobStepResult.Completed(0, 0, DescribeRefusal(progress));
        }

        if (!await store.IsCatalogueReadyAsync(nameof(PokemonCardsCatalogueImportJob), cancellationToken))
        {
            return JobStepResult.Completed(0, 0, "The history waits for the card import.");
        }

        var variants = await store.ReadMainVariantsAsync(settings.GameSlug, settings.MarketplaceSlug, cancellationToken);
        if (variants.Count < settings.MinimumCards)
        {
            return JobStepResult.Completed(0, 0, string.Create(CultureInfo.InvariantCulture, $"{variants.Count} of {settings.MinimumCards} cards imported; the history waits for them."));
        }

        var firstDay = progress.NextDay;
        int dayCount = 0, priceCount = 0, failedCount = 0;
        var longestDay = TimeSpan.Zero;
        while (dayCount < settings.DaysPerRun && progress.NextDay <= progress.LastDay && timeProvider.GetUtcNow().UtcDateTime + longestDay < context.DeadlineUtc)
        {
            if (dayCount > 0)
            {
                await Task.Delay(TimeSpan.FromSeconds(settings.SecondsBetweenDays), timeProvider, cancellationToken);
            }

            if (progress.FailedAttempts >= settings.MaximumAttemptsPerDay)
            {
                LogPassed(Name, progress.NextDay);
                failedCount++;
            }
            else
            {
                // Counted before the day starts, so a run that is cut off counts as well and one bad day never stops the import.
                var startedAt = timeProvider.GetTimestamp();
                await store.WriteProgressAsync(progress with { FailedAttempts = progress.FailedAttempts + 1 }, timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
                try
                {
                    priceCount += await ImportDayAsync(progress.NextDay, variants, cancellationToken);
                }
                catch (HttpRequestException refused) when (refused.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests)
                {
                    LogFailed(refused, Name, progress.NextDay);
                    progress = progress with { FailedAttempts = progress.FailedAttempts + 1, RefusedUntilUtc = timeProvider.GetUtcNow().UtcDateTime.AddHours(settings.HoursAfterRefusal) };
                    await store.WriteProgressAsync(progress, timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
                    return JobStepResult.Completed(dayCount, 1, DescribeRefusal(progress));
                }
                catch (Exception exception) when (exception is HttpRequestException or ExecutionRejectedException or JsonException or InvalidDataException or IOException)
                {
                    LogFailed(exception, Name, progress.NextDay);
                    failedCount++;
                    break;
                }

                longestDay = TimeSpan.FromTicks(Math.Max(longestDay.Ticks, timeProvider.GetElapsedTime(startedAt).Ticks));
            }

            dayCount++;
            progress = progress with { NextDay = progress.NextDay.AddDays(1), FailedAttempts = 0, RefusedUntilUtc = null };
            await store.WriteProgressAsync(progress, timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        }

        return JobStepResult.Completed(dayCount, failedCount, string.Create(
            CultureInfo.InvariantCulture,
            $"{dayCount} days read from {firstDay:yyyy-MM-dd} on, {priceCount} prices stored, {Math.Max(0, progress.LastDay.DayNumber - progress.NextDay.DayNumber + 1)} days left."));
    }

    private static string DescribeRefusal(HistoryImportProgress progress) =>
        string.Create(CultureInfo.InvariantCulture, $"The source refuses its archive; asked again after {progress.RefusedUntilUtc:yyyy-MM-dd HH:mm} UTC.");

    private async Task<int> ImportDayAsync(DateOnly day, IReadOnlyDictionary<string, int> variants, CancellationToken cancellationToken)
    {
        if (await archiveClient.GetPricesAsync(day, cancellationToken) is not { } prices)
        {
            return 0;
        }

        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        var importedAtUtc = new DateTime(nowUtc.Ticks - (nowUtc.Ticks % TimeSpan.TicksPerSecond), DateTimeKind.Utc);
        var rows = new List<SourcePriceDaily>();
        foreach (var price in prices.DistinctBy(price => price.ExternalItemIdentifier, StringComparer.Ordinal))
        {
            if (variants.TryGetValue(price.ExternalItemIdentifier, out var variant))
            {
                rows.Add(new SourcePriceDaily
                {
                    VariantIdentifier = variant,
                    SourceName = TcgCsvConnector.StaticConnectorName,
                    PriceDate = day,
                    PriceKind = SourcePriceKind.AverageSale,
                    PriceAmount = price.MarketPrice,
                    CurrencyCode = CurrencyCode,
                    ImportedAtUtc = importedAtUtc,
                });
            }
        }

        await writer.UpsertDailyAsync(rows, cancellationToken);
        return rows.Count;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "{JobName}: {Day} had no usable answer.")]
    private partial void LogFailed(Exception exception, string jobName, DateOnly day);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{JobName}: {Day} is left out after its last attempt.")]
    private partial void LogPassed(string jobName, DateOnly day);
}
