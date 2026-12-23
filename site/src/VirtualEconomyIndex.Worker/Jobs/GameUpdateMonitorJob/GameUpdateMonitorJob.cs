using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Ingestion.GameUpdates;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.GameUpdateMonitorJob;

/// <summary>
/// Records a new official game update, or a sharp move of an index, within minutes (task ING-057, growth playbook section 3.5):
/// <list type="bullet">
/// <item>A new post of the official feed becomes a <c>game_updates</c> row with status <c>Detected</c>, starts event mode and tells
/// the owner once. The first posts of a game, and posts older than event mode lasts, are stored without either.</item>
/// <item>An index that moved more than <c>GameUpdates:EventMode:IndexMovePercent</c> within the window starts event mode when none
/// is open, once per index and day.</item>
/// <item>While event mode is open the indexes are calculated more often than the hourly job does.</item>
/// <item>Released items get their first price, and updates the index value before them, for the release page.</item>
/// </list>
/// A failed feed request fails the run after the other steps are done; the next call retries.
/// </summary>
public sealed partial class GameUpdateMonitorJob(
    GameUpdateMonitorStore store,
    IGameNewsFeedSource newsFeedSource,
    IIndexCalculationRunner indexCalculationRunner,
    IOptions<GameUpdateSourcesOptions> sources,
    IOptions<GameUpdateMonitorJobOptions> options,
    IConfiguration configuration,
    TimeProvider timeProvider,
    ILogger<GameUpdateMonitorJob> logger) : IBackgroundJob
{
    private const int TitleLength = 200;

    public string Name => nameof(GameUpdateMonitorJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;

        var endedCount = await store.EndEventModesAsync(nowUtc, settings.EventMode.DurationHours, cancellationToken).ConfigureAwait(false);
        var (seenCount, newCount, failure) = await StoreNewPostsAsync(nowUtc, cancellationToken).ConfigureAwait(false);
        var movedIndexSlug = await StoreIndexMoveAsync(nowUtc, cancellationToken).ConfigureAwait(false);

        await store.FillIndexValuesAsync(settings.HeadlineIndexSlug, nowUtc.AddDays(-settings.IndexValueDays), cancellationToken).ConfigureAwait(false);
        var firstPriceCount = await store.StoreFirstPricesAsync(settings.FirstPriceMinimumMarketplaces, cancellationToken).ConfigureAwait(false);

        var isEventMode = await store.HasOpenEventModeAsync(cancellationToken).ConfigureAwait(false);
        var isCalculated = isEventMode && await CalculateIndexesWhenOldAsync(nowUtc, cancellationToken).ConfigureAwait(false);

        if (failure is not null)
        {
            // The run that fails now is not in job_runs yet, so one fewer is counted there.
            var earlierFailures = settings.ConsecutiveFailureErrorCount - 1;
            if (earlierFailures == 0 || await store.HaveLastRunsFailedAsync(Name, earlierFailures, cancellationToken).ConfigureAwait(false))
            {
                LogFeedKeepsFailing(failure, settings.ConsecutiveFailureErrorCount);
            }

            throw new InvalidOperationException("The news feed could not be read: " + failure.Message, failure);
        }

        var summary = string.Create(
            CultureInfo.InvariantCulture,
            $"{seenCount} posts seen, {newCount} new updates, {(movedIndexSlug is null ? "no sharp index move" : "sharp move of " + movedIndexSlug)}, {firstPriceCount} first prices, event mode {(isEventMode ? "on" : "off")} ({endedCount} ended){(isCalculated ? ", indexes calculated" : string.Empty)}");
        return JobStepResult.Completed(newCount + (movedIndexSlug is null ? 0 : 1) + firstPriceCount, 0, summary);
    }

    private async Task<(int SeenCount, int NewCount, Exception? Failure)> StoreNewPostsAsync(DateTime nowUtc, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var seenCount = 0;
        var newCount = 0;
        Exception? failure = null;
        foreach (var (gameSlug, gameIdentifier) in await store.ReadGamesAsync(sources.Value.Sources.Keys, cancellationToken).ConfigureAwait(false))
        {
            IReadOnlyList<GameNewsPost> posts;
            try
            {
                posts = await newsFeedSource.GetLatestAsync(gameSlug, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                failure = exception;
                continue;
            }

            seenCount += posts.Count;
            var knownKeys = await store.ReadSourceKeysAsync(gameIdentifier, GameUpdateSourceName.SteamNewsFeed, cancellationToken).ConfigureAwait(false);
            var isFirstRun = knownKeys.Count == 0;
            var newestQuietUtc = nowUtc.AddHours(-settings.EventMode.DurationHours);
            foreach (var post in posts.OrderBy(post => post.PublishedAtUtc).ThenBy(post => post.SourceKey, StringComparer.Ordinal))
            {
                if (!knownKeys.Add(post.SourceKey))
                {
                    continue;
                }

                var startsEventMode = !isFirstRun && post.PublishedAtUtc > newestQuietUtc;
                var update = new GameUpdate
                {
                    CreatedAtUtc = nowUtc,
                    GameIdentifier = gameIdentifier,
                    UpdateType = GameUpdateType.GameUpdate,
                    SourceName = GameUpdateSourceName.SteamNewsFeed,
                    SourceKey = post.SourceKey,
                    SourceUrl = post.Url,
                    Title = post.Title.Length > TitleLength ? post.Title[..TitleLength] : post.Title,
                    PublishedAtUtc = post.PublishedAtUtc,
                    DetectedAtUtc = nowUtc,
                    Status = GameUpdateStatus.Detected,
                    IndexValueBefore = await store.ReadIndexValueBeforeAsync(settings.HeadlineIndexSlug, post.PublishedAtUtc, cancellationToken).ConfigureAwait(false),
                    EventModeStartedAtUtc = startsEventMode ? nowUtc : null,
                };

                // Most posts share the title "Counter-Strike 2 Update"; the date makes the address of the page say which one it is.
                var slugSource = string.Create(CultureInfo.InvariantCulture, $"{update.Title} {post.PublishedAtUtc:yyyy-MM-dd}");
                var notice = startsEventMode ? CreateNotice(update, settings.HeadlineIndexSlug, changePercent: null) : null;
                await store.InsertAsync(update, slugSource, notice, cancellationToken).ConfigureAwait(false);
                newCount++;
                LogNewUpdate(gameSlug, update.Title, update.PublishedAtUtc, startsEventMode);
            }
        }

        return (seenCount, newCount, failure);
    }

    /// <summary>Starts event mode for the first index with a sharp move; returns its slug, or null.</summary>
    private async Task<string?> StoreIndexMoveAsync(DateTime nowUtc, CancellationToken cancellationToken)
    {
        var settings = options.Value.EventMode;
        if (await store.HasOpenEventModeAsync(cancellationToken).ConfigureAwait(false))
        {
            return null;
        }

        foreach (var move in await store.ReadIndexMovesAsync(nowUtc, settings.WindowHours, cancellationToken).ConfigureAwait(false))
        {
            var sourceKey = string.Create(CultureInfo.InvariantCulture, $"index-move:{move.IndexSlug}:{nowUtc:yyyy-MM-dd}");
            if (Math.Abs(move.ChangePercent) <= settings.IndexMovePercent
                || (await store.ReadSourceKeysAsync(move.GameIdentifier, GameUpdateSourceName.Manual, cancellationToken).ConfigureAwait(false)).Contains(sourceKey))
            {
                continue;
            }

            var update = new GameUpdate
            {
                CreatedAtUtc = nowUtc,
                GameIdentifier = move.GameIdentifier,
                UpdateType = GameUpdateType.Other,
                SourceName = GameUpdateSourceName.Manual,
                SourceKey = sourceKey,
                Title = string.Create(CultureInfo.InvariantCulture, $"{move.IndexName} moved {move.ChangePercent:0.0} percent in {settings.WindowHours} hours"),
                PublishedAtUtc = nowUtc,
                DetectedAtUtc = nowUtc,
                Status = GameUpdateStatus.Ignored,
                IndexValueBefore = move.ValueBefore,
                EventModeStartedAtUtc = nowUtc,
            };
            await store.InsertAsync(update, sourceKey, CreateNotice(update, move.IndexSlug, move.ChangePercent), cancellationToken).ConfigureAwait(false);
            LogIndexMove(move.IndexSlug, move.ChangePercent, settings.WindowHours);
            return move.IndexSlug;
        }

        return null;
    }

    private async Task<bool> CalculateIndexesWhenOldAsync(DateTime nowUtc, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var calculatedAtUtc = await store.ReadIndexValueTimeAsync(settings.HeadlineIndexSlug, cancellationToken).ConfigureAwait(false);
        if (calculatedAtUtc is null || calculatedAtUtc > nowUtc.AddSeconds(-settings.EventMode.IndexIntervalSeconds))
        {
            return false;
        }

        await indexCalculationRunner.CalculateAsync(nowUtc, cancellationToken).ConfigureAwait(false);
        return true;
    }

    private OwnerNotice? CreateNotice(GameUpdate update, string indexSlug, decimal? changePercent)
    {
        var recipient = configuration[GameUpdateMonitorJobOptions.OwnerRecipientKey];
        if (string.IsNullOrWhiteSpace(recipient))
        {
            return null;
        }

        var settings = options.Value.OwnerNotification;
        var payload = JsonSerializer.Serialize(new { title = update.Title, link = update.SourceUrl, indexSlug, changePercent });
        return new OwnerNotice(settings.ChannelType, recipient, settings.TemplateName, payload);
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "New update of {GameSlug}: {Title}, published {PublishedAtUtc}; starts event mode: {StartsEventMode}.")]
    private partial void LogNewUpdate(string gameSlug, string title, DateTime publishedAtUtc, bool startsEventMode);

    [LoggerMessage(EventId = 2, Level = LogLevel.Warning, Message = "The index {IndexSlug} moved {ChangePercent} percent in {WindowHours} hours; event mode started.")]
    private partial void LogIndexMove(string indexSlug, decimal changePercent, int windowHours);

    [LoggerMessage(EventId = 3, Level = LogLevel.Error, Message = "The news feed has failed {RunCount} runs in a row.")]
    private partial void LogFeedKeepsFailing(Exception exception, int runCount);
}
