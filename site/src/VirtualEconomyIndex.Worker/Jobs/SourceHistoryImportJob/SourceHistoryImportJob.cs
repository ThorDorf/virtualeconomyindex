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
/// others go on. A source can serve other games besides the main one (<c>Connectors:&lt;SourceName&gt;:Games</c>); they share its rate
/// limit and its pause, and the main game keeps most of the requests while it has series left. Any other failure is thrown, so the runner records <c>Failed</c> and repeats the step.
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

        var otherGames = await ReadOtherGamesAsync(enabledClients, game, cancellationToken);
        var statisticCount = 0;
        foreach (var client in enabledClients)
        {
            var source = state.For(client.SourceName);
            statisticCount += await ImportStatisticsAsync(client, game, state, source, source, context.DeadlineUtc, requestSource.Token, cancellationToken);
            foreach (var otherGame in otherGames.Where(other => Serves(client, other)))
            {
                var progress = state.For(client.SourceName, otherGame.Slug);
                statisticCount += await ImportStatisticsAsync(client, otherGame, state, source, progress, context.DeadlineUtc, requestSource.Token, cancellationToken);
            }
        }

        var walks = StartWalks(
            enabledClients,
            state,
            new GameSeries(game, SourceHistoryImportOrder.Create(variants, cohortPages.Pages, options.Value.MinimumMarketplacesOfFirstVariants)));
        if (enabledClients.Any(client => client.SupportsPerItemSeries && otherGames.Any(other => Serves(client, other))))
        {
            foreach (var otherGame in otherGames)
            {
                var variantsOfGame = await store.ReadVariantsOfOtherGameAsync(otherGame.Identifier, options.Value.MostListedItemsOfOtherGames, options.Value.MaximumItemsOfOtherGames, cancellationToken);
                var clientsOfGame = enabledClients.Where(client => Serves(client, otherGame)).ToList();
                if (variantsOfGame.Count > 0)
                {
                    walks.AddRange(StartWalks(clientsOfGame, state, new GameSeries(otherGame, SourceHistoryImportOrder.CreateForOtherGame(variantsOfGame)), isMainGame: false));
                }
            }
        }

        var importedCount = 0;
        var skippedCount = 0;
        while (importedCount + skippedCount < options.Value.VariantsPerStep)
        {
            var nowUtc = UtcNow();
            var walk = walks
                .Where(candidate => candidate.CanContinue(nowUtc))
                .OrderBy(candidate => candidate.Source.NextRequestAtUtc ?? DateTime.MinValue)
                .ThenBy(candidate => candidate.IsMainGame == (candidate.Source.MainGameRequestCount < options.Value.MainGameRequestsPerOtherGameRequest) ? 0 : 1)
                .ThenBy(candidate => candidate.IsMainGame ? null : candidate.Progress.LastRequestAtUtc)
                .FirstOrDefault();
            if (nowUtc >= context.DeadlineUtc || walk is null || walk.Source.NextRequestAtUtc >= context.DeadlineUtc)
            {
                break;
            }

            if (await NextVariantAsync(walk, nowUtc, cancellationToken) is not { } next)
            {
                walk.Progress.IsWalkComplete = true;
                continue;
            }

            if (await ImportSeriesAsync(walk, next, requestSource.Token, cancellationToken))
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

    private bool Serves(ISourceHistoryClient client, ImportGame otherGame) =>
        connectorOptions.Get(client.SourceName).Games.GetValueOrDefault(otherGame.Slug)?.Enabled == true;

    /// <summary>The games that at least one source serves besides the main one. A game that is not in the catalogue yet is left out.</summary>
    private async Task<List<ImportGame>> ReadOtherGamesAsync(List<ISourceHistoryClient> enabledClients, ImportGame mainGame, CancellationToken cancellationToken)
    {
        var slugs = enabledClients
            .SelectMany(client => connectorOptions.Get(client.SourceName).Games.Where(game => game.Value.Enabled).Select(game => game.Key))
            .Where(slug => slug != mainGame.Slug)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal);
        var games = new List<ImportGame>();
        foreach (var slug in slugs)
        {
            if (await store.ReadGameAsync(slug, cancellationToken) is { } game)
            {
                games.Add(game);
            }
        }

        return games;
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
        SourceProgress source,
        SourceProgress progress,
        DateTime deadlineUtc,
        CancellationToken requestToken,
        CancellationToken cancellationToken)
    {
        var nowUtc = UtcNow();
        if (nowUtc >= deadlineUtc
            || source.PausedUntilUtc > nowUtc
            || (!client.SupportsPerItemSeries && source.NextRequestAtUtc > nowUtc)
            || progress.StatisticsImportedAtUtc > nowUtc.AddHours(-options.Value.StatisticsRefreshHours))
        {
            return 0;
        }

        // A source with statistics only has one request per game; the next game waits for its rate limit, usually until the next run.
        if (!client.SupportsPerItemSeries)
        {
            source.NextRequestAtUtc = nowUtc.Add(TimeBetweenRequests(client.SourceName));
        }

        IReadOnlyList<SourceWindowStatistic> statistics;
        try
        {
            statistics = await client.GetWindowStatisticsAsync(game.SourceGameKey, requestToken);
        }
        catch (ConnectorPausedException paused)
        {
            source.PausedUntilUtc = paused.ResumeAtUtc;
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
            CountFailure(client.SourceName, source, progress, exception);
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
        GameSeries series,
        bool isMainGame = true)
    {
        var nowUtc = UtcNow();
        var walks = new List<SourceWalk>();
        foreach (var client in enabledClients.Where(client => client.SupportsPerItemSeries))
        {
            var source = state.For(client.SourceName);
            var progress = isMainGame ? source : state.For(client.SourceName, series.Game.Slug);
            if (progress.WalkStartedAtUtc is null
                || (progress.IsWalkComplete && progress.WalkStartedAtUtc <= nowUtc.AddDays(-options.Value.WalkRestartDays)))
            {
                progress.WalkStartedAtUtc = nowUtc;
                progress.IsWalkComplete = false;
                progress.Position = null;
                progress.CutOffVariantIdentifier = null;
            }

            walks.Add(new SourceWalk(client, source, progress, series));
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
        CancellationToken requestToken,
        CancellationToken cancellationToken)
    {
        var sourceName = walk.Client.SourceName;
        var source = walk.Source;
        var progress = walk.Progress;
        var variant = next.Variant;
        var nowUtc = UtcNow();
        var requestAtUtc = source.NextRequestAtUtc > nowUtc ? source.NextRequestAtUtc.Value : nowUtc;
        source.NextRequestAtUtc = requestAtUtc.Add(TimeBetweenRequests(sourceName));
        source.MainGameRequestCount = walk.IsMainGame ? source.MainGameRequestCount + 1 : 0;
        progress.LastRequestAtUtc = requestAtUtc;

        SourceItemHistory history;
        try
        {
            history = await walk.Client.GetItemHistoryAsync(walk.Game.SourceGameKey, variant.MarketHashName, requestToken);
        }
        catch (ConnectorPausedException paused)
        {
            source.PausedUntilUtc = paused.ResumeAtUtc;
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
            CountFailure(sourceName, source, progress, exception);
            return false;
        }

        progress.ConsecutiveFailureCount = 0;

        var importedAtUtc = WholeSeconds(UtcNow());
        foreach (var (name, points) in history.SeriesByName)
        {
            if (walk.VariantsByName.TryGetValue(name, out var stored))
            {
                await StoreSeriesAsync(stored, points, sourceName, importedAtUtc, cancellationToken);
                walk.StoredVariants.Add(stored.VariantIdentifier);
            }
        }

        if (history.Outfit is { } outfit)
        {
            await store.WriteOutfitAsync(variant.VariantIdentifier, outfit, cancellationToken);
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

    private void CountFailure(string sourceName, SourceProgress source, SourceProgress progress, Exception exception)
    {
        progress.ConsecutiveFailureCount++;
        LogUnusableAnswer(exception, sourceName, progress.ConsecutiveFailureCount);
        if (progress.ConsecutiveFailureCount >= options.Value.FailuresBeforePause)
        {
            progress.ConsecutiveFailureCount = 0;
            source.PausedUntilUtc = UtcNow().AddMinutes(options.Value.FailurePauseMinutes);
            LogPaused(sourceName, source.PausedUntilUtc.Value);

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

    private TimeSpan TimeBetweenRequests(string sourceName)
    {
        var rateLimit = connectorOptions.Get(sourceName).RateLimit;
        return TimeSpan.FromSeconds((double)rateLimit.PeriodSeconds / Math.Max(1, rateLimit.TokensPerPeriod));
    }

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

    /// <summary>The variants of one game in the order of their import, and by market hash name.</summary>
    private sealed class GameSeries
    {
        public GameSeries(ImportGame game, IReadOnlyList<(VariantPosition Position, ImportVariant Variant)> order)
        {
            Game = game;
            Order = order;
            foreach (var (_, variant) in order)
            {
                VariantsByName.TryAdd(variant.MarketHashName, variant);
            }
        }

        public ImportGame Game { get; }

        public IReadOnlyList<(VariantPosition Position, ImportVariant Variant)> Order { get; }

        public Dictionary<string, ImportVariant> VariantsByName { get; } = new(StringComparer.Ordinal);
    }

    /// <summary>One source's way through the ordered variants of one game in this step.</summary>
    private sealed class SourceWalk
    {
        private readonly IReadOnlyList<(VariantPosition Position, ImportVariant Variant)> order;
        private int nextIndex;

        public SourceWalk(ISourceHistoryClient client, SourceProgress source, SourceProgress progress, GameSeries series)
        {
            Client = client;
            Source = source;
            Progress = progress;
            Game = series.Game;
            VariantsByName = series.VariantsByName;
            order = series.Order;
            while (progress.Position is not null && nextIndex < order.Count && order[nextIndex].Position.CompareTo(progress.Position) <= 0)
            {
                nextIndex++;
            }
        }

        public ISourceHistoryClient Client { get; }

        public ImportGame Game { get; }

        public Dictionary<string, ImportVariant> VariantsByName { get; }

        /// <summary>The pause, the rate limit and the shares of the whole source; for the main game the same object as <see cref="Progress"/>.</summary>
        public SourceProgress Source { get; }

        public SourceProgress Progress { get; }

        public bool IsMainGame => ReferenceEquals(Source, Progress);

        public Queue<(VariantPosition Position, ImportVariant Variant)> Batch { get; } = new();

        /// <summary>The variants whose series this step has stored, also those that came with the answer for another variant.</summary>
        public HashSet<int> StoredVariants { get; } = [];

        public int RemainingCount => Progress.IsWalkComplete ? 0 : Batch.Count + order.Count - nextIndex;

        public bool CanContinue(DateTime nowUtc) => !Progress.IsWalkComplete && !(Source.PausedUntilUtc > nowUtc);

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
