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

namespace VirtualEconomyIndex.Worker.Jobs.TradingCardsHistoryImportJob;

/// <summary>
/// Imports the market prices of the last year from the daily archive of TCGCSV into <c>source_price_daily</c> (decision DATA-10),
/// from where <see cref="HistoryBackcastJob.HistoryBackcastJob"/> takes them. It goes from the oldest day to
/// yesterday, because the backcast looks at the newest imported day to see that a series has grown. The file of a day holds every
/// card game and the source asks that none is downloaded twice, so one download serves all games that wait for that day, and the
/// progress is kept after every day. A game that starts later first catches up on its own.
/// </summary>
public sealed partial class TradingCardsHistoryImportJob(
    ITcgCsvArchiveClient archiveClient,
    TradingCardsHistoryImportStore store,
    ISourceHistoryWriter writer,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<TcgCsvOptions> cardOptions,
    IOptions<TradingCardsHistoryImportJobOptions> options,
    TimeProvider timeProvider,
    ILogger<TradingCardsHistoryImportJob> logger) : IBackgroundJob
{
    private const string CurrencyCode = "USD";

    /// <summary>The name of the source of every card game; a card belongs to one game, so the names never meet.</summary>
    private const string SourceName = "TcgCsv";

    public string Name => nameof(TradingCardsHistoryImportJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var settings = options.Value;
        var games = new List<CardGame>();
        var waiting = new List<string>();
        foreach (var (slug, game) in settings.Games.Where(entry => entry.Value.Enabled))
        {
            var (ready, reason) = await PrepareAsync(slug, game, settings, cancellationToken);
            if (ready is not null)
            {
                games.Add(ready);
            }
            else
            {
                waiting.Add($"{slug}: {reason}");
            }
        }

        if (games.Count == 0)
        {
            return JobStepResult.Completed(0, 0, string.Join(' ', waiting));
        }

        int dayCount = 0, priceCount = 0, failedCount = 0;
        var firstDay = games.Min(game => game.Progress.NextDay);
        var longestDay = TimeSpan.Zero;
        while (dayCount < settings.DaysPerRun && timeProvider.GetUtcNow().UtcDateTime + longestDay < context.DeadlineUtc)
        {
            var open = games.Where(game => game.Progress.NextDay <= game.Progress.LastDay).ToList();
            if (open.Count == 0)
            {
                break;
            }

            if (dayCount > 0)
            {
                await Task.Delay(TimeSpan.FromSeconds(settings.SecondsBetweenDays), timeProvider, cancellationToken);
            }

            var day = open.Min(game => game.Progress.NextDay);
            var ofDay = open.Where(game => game.Progress.NextDay == day).ToList();
            var attempts = ofDay.Max(game => game.Progress.FailedAttempts);
            if (attempts >= settings.MaximumAttemptsPerDay)
            {
                LogPassed(Name, day);
                failedCount++;
            }
            else
            {
                // Counted before the day starts, so a run that is cut off counts as well and one bad day never stops the import.
                var startedAt = timeProvider.GetTimestamp();
                await SaveAsync(ofDay, progress => progress with { FailedAttempts = attempts + 1 }, cancellationToken);
                try
                {
                    priceCount += await ImportDayAsync(day, ofDay, cancellationToken);
                }
                catch (HttpRequestException refused) when (refused.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests)
                {
                    // The archive is closed for every game, also for one that is ahead of this day, and the day has not failed.
                    LogFailed(refused, Name, day);
                    var refusedUntilUtc = timeProvider.GetUtcNow().UtcDateTime.AddHours(settings.HoursAfterRefusal);
                    await SaveAsync(ofDay, progress => progress with { FailedAttempts = attempts }, cancellationToken);
                    await SaveAsync(open, progress => progress with { RefusedUntilUtc = refusedUntilUtc }, cancellationToken);
                    return JobStepResult.Completed(dayCount, 1, DescribeRefusal(refusedUntilUtc));
                }
                catch (Exception exception) when (exception is HttpRequestException or ExecutionRejectedException or JsonException or InvalidDataException or IOException)
                {
                    LogFailed(exception, Name, day);
                    failedCount++;
                    break;
                }

                longestDay = TimeSpan.FromTicks(Math.Max(longestDay.Ticks, timeProvider.GetElapsedTime(startedAt).Ticks));
            }

            dayCount++;
            await SaveAsync(ofDay, progress => progress with { NextDay = day.AddDays(1), FailedAttempts = 0, RefusedUntilUtc = null }, cancellationToken);
        }

        var daysLeft = games.Max(game => Math.Max(0, game.Progress.LastDay.DayNumber - game.Progress.NextDay.DayNumber + 1));
        return JobStepResult.Completed(dayCount, failedCount, string.Create(
            CultureInfo.InvariantCulture,
            $"{dayCount} days read from {firstDay:yyyy-MM-dd} on, {priceCount} prices stored, {daysLeft} days left."));
    }

    private static string DescribeRefusal(DateTime refusedUntilUtc) =>
        string.Create(CultureInfo.InvariantCulture, $"The source refuses its archive; asked again after {refusedUntilUtc:yyyy-MM-dd HH:mm} UTC.");

    /// <summary>The game with its cards and its progress, or why it has nothing to import now.</summary>
    private async Task<(CardGame? Game, string Reason)> PrepareAsync(string slug, TradingCardGameOptions game, TradingCardsHistoryImportJobOptions settings, CancellationToken cancellationToken)
    {
        if (!connectorOptions.Get(game.ConnectorName).Enabled)
        {
            return (null, "The connector is switched off.");
        }

        var yesterday = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime).AddDays(-1);
        var progress = await store.ReadProgressAsync(game.ProgressName, cancellationToken) ?? new HistoryImportProgress(yesterday.AddDays(1 - settings.MaximumDays), yesterday, 0);
        if (progress.NextDay > progress.LastDay)
        {
            return (null, "Every day is imported.");
        }

        if (progress.RefusedUntilUtc is { } refusedUntilUtc && refusedUntilUtc > timeProvider.GetUtcNow().UtcDateTime)
        {
            return (null, DescribeRefusal(refusedUntilUtc));
        }

        if (!await store.IsCatalogueReadyAsync(game.CatalogueJobName, cancellationToken))
        {
            return (null, "The history waits for the card import.");
        }

        var gameSlug = game.GameSlug.Length > 0 ? game.GameSlug : slug;
        var variants = game.ProductAttribute.Length > 0
            ? await store.ReadMainVariantsByProductAsync(gameSlug, game.ProductAttribute, game.Finish, cancellationToken)
            : await store.ReadMainVariantsAsync(gameSlug, game.MarketplaceSlug, game.SealedKinds, cancellationToken);
        return variants.Count < game.MinimumCards
            ? (null, string.Create(CultureInfo.InvariantCulture, $"{variants.Count} of {game.MinimumCards} cards imported; the history waits for them."))
            : (new CardGame(game.ProgressName, game.CategoryIdentifier ?? cardOptions.Get(game.ConnectorName).CategoryIdentifier, SelectVariants(variants, game, progress), progress), string.Empty);
    }

    /// <summary>The variants with the first day each is imported from.</summary>
    internal static Dictionary<string, (int Variant, DateOnly FirstDay)> SelectVariants(
        IReadOnlyDictionary<string, (int Variant, int Place)> variants, TradingCardGameOptions game, HistoryImportProgress progress)
    {
        var firstDayOfLaterCards = progress.LastDay.AddDays(1 - game.LaterCardsMaximumDays);
        return variants.ToDictionary(
            entry => entry.Key,
            entry => (entry.Value.Variant, game.CardsWithFullHistory == 0 || entry.Value.Place < game.CardsWithFullHistory ? DateOnly.MinValue : firstDayOfLaterCards),
            StringComparer.Ordinal);
    }

    private async Task SaveAsync(IEnumerable<CardGame> games, Func<HistoryImportProgress, HistoryImportProgress> change, CancellationToken cancellationToken)
    {
        foreach (var game in games)
        {
            game.Progress = change(game.Progress);
            await store.WriteProgressAsync(game.ProgressName, game.Progress, timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        }
    }

    private async Task<int> ImportDayAsync(DateOnly day, List<CardGame> games, CancellationToken cancellationToken)
    {
        if (await archiveClient.GetPricesAsync(day, [.. games.Select(game => game.CategoryIdentifier)], cancellationToken) is not { } prices)
        {
            return 0;
        }

        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        var importedAtUtc = new DateTime(nowUtc.Ticks - (nowUtc.Ticks % TimeSpan.TicksPerSecond), DateTimeKind.Utc);
        var rows = new List<SourcePriceDaily>();
        foreach (var game in games)
        {
            foreach (var price in prices[game.CategoryIdentifier].DistinctBy(price => price.ExternalItemIdentifier, StringComparer.Ordinal))
            {
                if (game.Variants.TryGetValue(price.ExternalItemIdentifier, out var target) && day >= target.FirstDay)
                {
                    rows.Add(new SourcePriceDaily
                    {
                        VariantIdentifier = target.Variant,
                        SourceName = SourceName,
                        PriceDate = day,
                        PriceKind = SourcePriceKind.AverageSale,
                        PriceAmount = price.MarketPrice,
                        CurrencyCode = CurrencyCode,
                        ImportedAtUtc = importedAtUtc,
                    });
                }
            }
        }

        await writer.UpsertDailyAsync(rows, cancellationToken);
        return rows.Count;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "{JobName}: {Day} had no usable answer.")]
    private partial void LogFailed(Exception exception, string jobName, DateOnly day);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{JobName}: {Day} is left out after its last attempt.")]
    private partial void LogPassed(string jobName, DateOnly day);

    /// <summary>One card game with days left to import.</summary>
    private sealed class CardGame(string progressName, int categoryIdentifier, IReadOnlyDictionary<string, (int Variant, DateOnly FirstDay)> variants, HistoryImportProgress progress)
    {
        public string ProgressName { get; } = progressName;

        public int CategoryIdentifier { get; } = categoryIdentifier;

        public IReadOnlyDictionary<string, (int Variant, DateOnly FirstDay)> Variants { get; } = variants;

        public HistoryImportProgress Progress { get; set; } = progress;
    }
}
