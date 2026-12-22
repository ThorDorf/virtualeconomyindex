using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Domain.SourceHistory;
using VirtualEconomyIndex.Ingestion.History.Contract;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.SourceHistoryImportJob;

/// <summary>
/// Imports every enabled <see cref="ISourceHistoryClient"/> into <c>source_sales_statistics</c> and <c>source_price_daily</c>
/// (task ING-062, decision DATA-10). Requests are sent one after the other; the next one always goes to the source whose
/// rate limit allows a request first, so a slow source never holds back a fast one. A variant for which a source answers 404,
/// has no sales or is paused is left out until that source's next walk; a paused source rests until its pause ends while the
/// others go on. Any other failure is thrown, so the runner records <c>Failed</c> and repeats the step.
/// </summary>
public sealed partial class SourceHistoryImportJob(
    IEnumerable<ISourceHistoryClient> clients,
    ISourceHistoryImportStore store,
    ISourceHistoryWriter writer,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptions<SourceHistoryImportJobOptions> options,
    TimeProvider timeProvider,
    ILogger<SourceHistoryImportJob> logger) : IBackgroundJob
{
    /// <summary>The decimals of the price columns (<c>DECIMAL(18,4)</c>).</summary>
    private const int PriceDecimalPlaces = 4;

    public string Name => nameof(SourceHistoryImportJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var enabledClients = clients.Where(client => connectorOptions.Get(client.SourceName).Enabled).ToList();
        if (enabledClients.Count == 0)
        {
            return JobStepResult.Completed(0, 0, "No history source is enabled.");
        }

        var game = await store.ReadGameAsync(options.Value.GameSlug, cancellationToken)
            ?? throw new InvalidOperationException($"The game '{options.Value.GameSlug}' of SourceHistoryImport:GameSlug does not exist or has no source game key.");
        var variants = await store.ReadVariantsAsync(game.Identifier, cancellationToken);
        if (variants.Count == 0)
        {
            return JobStepResult.Completed(0, 0, "The catalogue has no variants yet.");
        }

        var state = await LoadStateAsync(context.SavedState, cancellationToken);
        var cohortPages = await store.ReadCohortPagesAsync(game.Identifier, cancellationToken);
        if (!string.Equals(state.CohortKey, cohortPages.CohortKey, StringComparison.Ordinal))
        {
            state.CohortKey = cohortPages.CohortKey;
            foreach (var progress in state.Sources.Values)
            {
                progress.WalkStartedAtUtc = null;
                progress.ConsecutiveFailureCount = 0;
                progress.PositionBeforeFailures = null;
                progress.ReturnedToVariantIdentifier = null;
            }
        }

        // A request still open at the deadline is cut off, so that the step ends in time.
        var untilDeadline = context.DeadlineUtc - UtcNow();
        using var deadlineSource = new CancellationTokenSource(untilDeadline > TimeSpan.Zero ? untilDeadline : TimeSpan.Zero, timeProvider);
        using var requestSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, deadlineSource.Token);

        var statisticCount = 0;
        foreach (var client in enabledClients)
        {
            statisticCount += await ImportStatisticsAsync(client, game, state, context.DeadlineUtc, requestSource.Token, cancellationToken);
        }

        var walks = StartWalks(enabledClients, state, SourceHistoryImportOrder.Create(variants, cohortPages.Pages, options.Value.MinimumMarketplacesOfFirstVariants));
        var variantsByName = new Dictionary<string, ImportVariant>(variants.Count, StringComparer.Ordinal);
        foreach (var variant in variants)
        {
            variantsByName.TryAdd(variant.MarketHashName, variant);
        }

        var importedCount = 0;
        var skippedCount = 0;
        while (importedCount + skippedCount < options.Value.VariantsPerStep)
        {
            var nowUtc = UtcNow();
            var walk = walks
                .Where(candidate => candidate.CanContinue(nowUtc))
                .MinBy(candidate => candidate.Progress.NextRequestAtUtc ?? DateTime.MinValue);
            if (nowUtc >= context.DeadlineUtc || walk is null || walk.Progress.NextRequestAtUtc >= context.DeadlineUtc)
            {
                break;
            }

            if (await NextVariantAsync(walk, nowUtc, cancellationToken) is not { } next)
            {
                walk.Progress.IsWalkComplete = true;
                continue;
            }

            if (await ImportSeriesAsync(walk, next, variantsByName, game, requestSource.Token, cancellationToken))
            {
                importedCount++;
            }
            else
            {
                skippedCount++;
            }
        }

        var remainingCount = walks.Sum(walk => walk.RemainingCount);
        var summary = string.Create(
            CultureInfo.InvariantCulture,
            $"{statisticCount} window statistics, {importedCount} series imported, {skippedCount} variants skipped, {remainingCount} left.");
        LogStep(Name, statisticCount, importedCount, skippedCount, remainingCount);

        // Without a request in this step there is nothing to do before a pause or a rate limit ends, so the run ends too: the
        // runner would otherwise repeat empty steps until the budget of the call is used. The progress row keeps the position.
        if (importedCount + skippedCount > 0 && walks.Any(walk => walk.CanContinue(UtcNow())))
        {
            return JobStepResult.Continue(state.Serialise(), importedCount, skippedCount, remainingCount, summary);
        }

        await store.WriteProgressAsync(state.Serialise(), UtcNow(), cancellationToken);
        return JobStepResult.Completed(importedCount, skippedCount, summary);
    }

    private async Task<SourceHistoryImportJobState> LoadStateAsync(string? savedState, CancellationToken cancellationToken)
    {
        var kept = SourceHistoryImportJobState.Parse(await store.ReadProgressAsync(cancellationToken));
        if (SourceHistoryImportJobState.Parse(savedState) is not { } state)
        {
            return kept ?? new SourceHistoryImportJobState();
        }

        // A step that failed after its statistics import lost its saved state but not the progress row.
        foreach (var (sourceName, progress) in kept?.Sources ?? [])
        {
            var current = state.For(sourceName);
            if (current.StatisticsImportedAtUtc is null || progress.StatisticsImportedAtUtc > current.StatisticsImportedAtUtc)
            {
                current.StatisticsImportedAtUtc = progress.StatisticsImportedAtUtc;
            }
        }

        return state;
    }

    private async Task<int> ImportStatisticsAsync(
        ISourceHistoryClient client,
        ImportGame game,
        SourceHistoryImportJobState state,
        DateTime deadlineUtc,
        CancellationToken requestToken,
        CancellationToken cancellationToken)
    {
        var progress = state.For(client.SourceName);
        var nowUtc = UtcNow();
        if (nowUtc >= deadlineUtc
            || progress.PausedUntilUtc > nowUtc
            || progress.StatisticsImportedAtUtc > nowUtc.AddHours(-options.Value.StatisticsRefreshHours))
        {
            return 0;
        }

        IReadOnlyList<SourceWindowStatistic> statistics;
        try
        {
            statistics = await client.GetWindowStatisticsAsync(game.SourceGameKey, requestToken);
        }
        catch (ConnectorPausedException paused)
        {
            progress.PausedUntilUtc = paused.ResumeAtUtc;
            LogPaused(client.SourceName, paused.ResumeAtUtc);
            return 0;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            LogStatisticsCutOff(client.SourceName);
            return 0;
        }
        catch (Exception exception) when (IsUnusableAnswer(exception))
        {
            CountFailure(client.SourceName, progress, exception);
            return 0;
        }

        var rows = new List<SourceSalesStatistic>(statistics.Count);
        if (statistics.Count > 0)
        {
            var names = statistics.Select(statistic => statistic.MarketHashName).ToHashSet(StringComparer.Ordinal);
            var identifiers = await writer.GetVariantIdentifiersAsync(game.Slug, names, cancellationToken);
            var observedAtUtc = WholeSeconds(nowUtc);
            foreach (var statistic in statistics)
            {
                if (identifiers.TryGetValue(statistic.MarketHashName, out var variantIdentifier))
                {
                    rows.Add(ToRow(statistic, checked((int)variantIdentifier), client.SourceName, observedAtUtc));
                }
            }

            await writer.UpsertStatisticsAsync(rows, cancellationToken);
            LogStatistics(client.SourceName, identifiers.Count, names.Count - identifiers.Count, rows.Count);
        }

        progress.StatisticsImportedAtUtc = nowUtc;
        progress.ConsecutiveFailureCount = 0;
        await store.WriteProgressAsync(state.Serialise(), nowUtc, cancellationToken);
        return rows.Count;
    }

    private List<SourceWalk> StartWalks(
        List<ISourceHistoryClient> enabledClients,
        SourceHistoryImportJobState state,
        IReadOnlyList<(VariantPosition Position, ImportVariant Variant)> order)
    {
        var nowUtc = UtcNow();
        var walks = new List<SourceWalk>();
        foreach (var client in enabledClients.Where(client => client.SupportsPerItemSeries))
        {
            var progress = state.For(client.SourceName);
            if (progress.WalkStartedAtUtc is null
                || (progress.IsWalkComplete && progress.WalkStartedAtUtc <= nowUtc.AddDays(-options.Value.WalkRestartDays)))
            {
                progress.WalkStartedAtUtc = nowUtc;
                progress.IsWalkComplete = false;
                progress.Position = null;
                progress.CutOffVariantIdentifier = null;
            }

            walks.Add(new SourceWalk(client, progress, order));
        }

        return walks;
    }

    /// <summary>The next variant whose series is not fresh, or null at the end of the walk; fresh ones are passed. Fresh is half the refresh
    /// interval. Walks start more often than that, because the order changes during a walk and a variant can move to a place it has passed.</summary>
    private async Task<(VariantPosition Position, ImportVariant Variant)?> NextVariantAsync(SourceWalk walk, DateTime nowUtc, CancellationToken cancellationToken)
    {
        while (true)
        {
            while (walk.Batch.TryDequeue(out var next))
            {
                if (!walk.StoredVariants.Contains(next.Variant.VariantIdentifier))
                {
                    return next;
                }
            }

            var batch = walk.TakeBatch(options.Value.VariantsPerStep);
            if (batch.Count == 0)
            {
                return null;
            }

            var fresh = await store.ReadFreshVariantsAsync(
                walk.Client.SourceName,
                [.. batch.Select(entry => entry.Variant.VariantIdentifier)],
                nowUtc.AddDays(-options.Value.SeriesRefreshDays / 2.0),
                cancellationToken);
            foreach (var entry in batch.Where(entry => !fresh.Contains(entry.Variant.VariantIdentifier)))
            {
                walk.Batch.Enqueue(entry);
            }
        }
    }

    /// <summary>Requests one series and stores it, with those of related variants in the same answer; false when the variant was skipped.</summary>
    private async Task<bool> ImportSeriesAsync(
        SourceWalk walk,
        (VariantPosition Position, ImportVariant Variant) next,
        Dictionary<string, ImportVariant> variantsByName,
        ImportGame game,
        CancellationToken requestToken,
        CancellationToken cancellationToken)
    {
        var sourceName = walk.Client.SourceName;
        var progress = walk.Progress;
        var variant = next.Variant;
        var nowUtc = UtcNow();
        var rateLimit = connectorOptions.Get(sourceName).RateLimit;
        var requestAtUtc = progress.NextRequestAtUtc > nowUtc ? progress.NextRequestAtUtc.Value : nowUtc;
        progress.NextRequestAtUtc = requestAtUtc.AddSeconds((double)rateLimit.PeriodSeconds / Math.Max(1, rateLimit.TokensPerPeriod));

        IReadOnlyDictionary<string, IReadOnlyList<SourceDailyPoint>> seriesByName;
        try
        {
            seriesByName = await walk.Client.GetDailySeriesWithRelatedAsync(game.SourceGameKey, variant.MarketHashName, requestToken);
        }
        catch (ConnectorPausedException paused)
        {
            progress.PausedUntilUtc = paused.ResumeAtUtc;
            walk.MoveTo(next.Position);
            LogPaused(sourceName, paused.ResumeAtUtc);
            LogSkipped(sourceName, variant.VariantIdentifier, "the source is paused");
            return false;
        }
        catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.NotFound)
        {
            walk.MoveTo(next.Position);
            LogSkipped(sourceName, variant.VariantIdentifier, "the source answered 404");
            return false;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // The first time the next step asks again; a variant that is cut off twice does not hold up the walk.
            if (progress.CutOffVariantIdentifier == variant.VariantIdentifier)
            {
                walk.MoveTo(next.Position);
            }

            progress.CutOffVariantIdentifier = variant.VariantIdentifier;
            LogSkipped(sourceName, variant.VariantIdentifier, "the step ended before the source answered");
            return false;
        }
        catch (Exception exception) when (IsUnusableAnswer(exception))
        {
            if (progress.ConsecutiveFailureCount == 0)
            {
                progress.FirstFailedVariantIdentifier = variant.VariantIdentifier;
                progress.PositionBeforeFailures = progress.Position;
            }

            walk.MoveTo(next.Position);
            LogSkipped(sourceName, variant.VariantIdentifier, "the source gave no usable answer");
            CountFailure(sourceName, progress, exception);
            return false;
        }

        progress.ConsecutiveFailureCount = 0;

        var importedAtUtc = WholeSeconds(UtcNow());
        foreach (var (name, points) in seriesByName)
        {
            if (variantsByName.TryGetValue(name, out var stored))
            {
                await StoreSeriesAsync(stored, points, sourceName, importedAtUtc, cancellationToken);
                walk.StoredVariants.Add(stored.VariantIdentifier);
            }
        }

        walk.MoveTo(next.Position);
        return true;
    }

    private async Task StoreSeriesAsync(
        ImportVariant variant,
        IReadOnlyList<SourceDailyPoint> points,
        string sourceName,
        DateTime importedAtUtc,
        CancellationToken cancellationToken)
    {
        var keptDays = variant.IsDefaultVariant || variant.IsIndexConstituent ? options.Value.MaximumDays : options.Value.MaximumDaysOfOtherVariants;
        var firstDay = DateOnly.FromDateTime(importedAtUtc).AddDays(-keptDays);
        var rows = ToRows(points, variant.VariantIdentifier, sourceName, firstDay, importedAtUtc);
        await writer.UpsertDailyAsync(rows, cancellationToken);
        LogSeries(sourceName, variant.VariantIdentifier, rows.Count);
    }

    /// <summary>An error status, a broken connection, a body that is not what the source documents, or a request the resilience handler gave up on.</summary>
    private static bool IsUnusableAnswer(Exception exception) =>
        exception is HttpRequestException or ExecutionRejectedException or JsonException or FormatException or InvalidDataException or IOException;

    private void CountFailure(string sourceName, SourceProgress progress, Exception exception)
    {
        progress.ConsecutiveFailureCount++;
        LogUnusableAnswer(exception, sourceName, progress.ConsecutiveFailureCount);
        if (progress.ConsecutiveFailureCount >= options.Value.FailuresBeforePause)
        {
            progress.ConsecutiveFailureCount = 0;
            progress.PausedUntilUtc = UtcNow().AddMinutes(options.Value.FailurePauseMinutes);
            LogPaused(sourceName, progress.PausedUntilUtc.Value);

            // An outage costs no variant its history; variants that fail again after the rest are passed.
            if (progress.FirstFailedVariantIdentifier is { } firstFailed && firstFailed != progress.ReturnedToVariantIdentifier)
            {
                progress.ReturnedToVariantIdentifier = firstFailed;
                progress.Position = progress.PositionBeforeFailures;
            }
        }
    }

    private static List<SourcePriceDaily> ToRows(IReadOnlyList<SourceDailyPoint> points, int variantIdentifier, string sourceName, DateOnly firstDay, DateTime importedAtUtc)
    {
        var rows = new List<SourcePriceDaily>(points.Count);
        foreach (var point in points)
        {
            var price = Math.Round(point.Price, PriceDecimalPlaces, MidpointRounding.AwayFromZero);
            if (price <= 0m || point.Date < firstDay)
            {
                continue;
            }

            rows.Add(new SourcePriceDaily
            {
                VariantIdentifier = variantIdentifier,
                SourceName = sourceName,
                PriceDate = point.Date,
                PriceKind = Enum.Parse<SourcePriceKind>(point.PriceKind),
                PriceAmount = price,
                CurrencyCode = point.CurrencyCode,
                Volume = point.Volume,
                ImportedAtUtc = importedAtUtc,
            });
        }

        return rows;
    }

    private static SourceSalesStatistic ToRow(SourceWindowStatistic statistic, int variantIdentifier, string sourceName, DateTime observedAtUtc) => new()
    {
        VariantIdentifier = variantIdentifier,
        SourceName = sourceName,
        WindowDays = statistic.WindowDays,
        MinimumPrice = statistic.Minimum,
        MaximumPrice = statistic.Maximum,
        AveragePrice = statistic.Average,
        MedianPrice = statistic.Median,
        Volume = statistic.Volume,
        CurrencyCode = statistic.CurrencyCode,
        ObservedAtUtc = observedAtUtc,
    };

    private DateTime UtcNow() => timeProvider.GetUtcNow().UtcDateTime;

    private static DateTime WholeSeconds(DateTime value) => new(value.Ticks - (value.Ticks % TimeSpan.TicksPerSecond), DateTimeKind.Utc);

    [LoggerMessage(Level = LogLevel.Information, Message = "{JobName}: {StatisticCount} window statistics, {ImportedCount} series imported, {SkippedCount} variants skipped, {RemainingCount} left.")]
    private partial void LogStep(string jobName, int statisticCount, int importedCount, int skippedCount, int remainingCount);

    [LoggerMessage(Level = LogLevel.Information, Message = "History source {SourceName}: {MatchedCount} names matched, {UnmatchedCount} unmatched, {RowCount} window statistics stored.")]
    private partial void LogStatistics(string sourceName, int matchedCount, int unmatchedCount, int rowCount);

    [LoggerMessage(Level = LogLevel.Debug, Message = "History source {SourceName}: {RowCount} days stored for variant {VariantIdentifier}.")]
    private partial void LogSeries(string sourceName, int variantIdentifier, int rowCount);

    [LoggerMessage(Level = LogLevel.Information, Message = "History source {SourceName}: variant {VariantIdentifier} skipped, {Reason}.")]
    private partial void LogSkipped(string sourceName, int variantIdentifier, string reason);

    [LoggerMessage(Level = LogLevel.Warning, Message = "History source {SourceName} gave no usable answer, {FailureCount} in a row.")]
    private partial void LogUnusableAnswer(Exception exception, string sourceName, int failureCount);

    [LoggerMessage(Level = LogLevel.Warning, Message = "History source {SourceName} is paused until {ResumeAtUtc:O}; the other sources go on.")]
    private partial void LogPaused(string sourceName, DateTime resumeAtUtc);

    [LoggerMessage(Level = LogLevel.Warning, Message = "History source {SourceName}: the step ended before the window statistics arrived; the next run asks again.")]
    private partial void LogStatisticsCutOff(string sourceName);

    /// <summary>One source's way through the ordered variants in this step.</summary>
    private sealed class SourceWalk
    {
        private readonly IReadOnlyList<(VariantPosition Position, ImportVariant Variant)> order;
        private int nextIndex;

        public SourceWalk(ISourceHistoryClient client, SourceProgress progress, IReadOnlyList<(VariantPosition Position, ImportVariant Variant)> order)
        {
            Client = client;
            Progress = progress;
            this.order = order;
            while (progress.Position is not null && nextIndex < order.Count && order[nextIndex].Position.CompareTo(progress.Position) <= 0)
            {
                nextIndex++;
            }
        }

        public ISourceHistoryClient Client { get; }

        public SourceProgress Progress { get; }

        public Queue<(VariantPosition Position, ImportVariant Variant)> Batch { get; } = new();

        /// <summary>The variants whose series this step has stored, also those that came with the answer for another variant.</summary>
        public HashSet<int> StoredVariants { get; } = [];

        public int RemainingCount => Progress.IsWalkComplete ? 0 : Batch.Count + order.Count - nextIndex;

        public bool CanContinue(DateTime nowUtc) => !Progress.IsWalkComplete && !(Progress.PausedUntilUtc > nowUtc);

        public List<(VariantPosition Position, ImportVariant Variant)> TakeBatch(int count)
        {
            var batch = order.Skip(nextIndex).Take(count).ToList();
            nextIndex += batch.Count;
            return batch;
        }

        public void MoveTo(VariantPosition position)
        {
            Progress.Position = position;
            Progress.CutOffVariantIdentifier = null;
        }
    }
}
