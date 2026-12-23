using System.Globalization;
using System.Runtime.ExceptionServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Health;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Matching;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Writing;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Polling;

/// <summary>
/// Polls one connector and runs the pipeline of architecture section 5.2 end to end: kill switch, catalogue match,
/// change detection and writing, connector health. The job is named <c>ConnectorPollingJob:&lt;ConnectorName&gt;</c> and
/// its schedule is <c>Jobs:ConnectorPollingJob:&lt;ConnectorName&gt;</c>.
/// </summary>
/// <remarks>
/// <para>Kill switch: <c>Connectors:&lt;ConnectorName&gt;:Enabled</c> is read with <see cref="IOptionsMonitor{TOptions}"/> at
/// every step; when it is false the step sends, writes and records nothing.</para>
/// <para>Game: <c>Connectors:&lt;ConnectorName&gt;:GameSlug</c>, else <c>ConnectorPolling:DefaultGameSlug</c>. A connector that
/// also serves other games has one more job per game of <c>Connectors:&lt;ConnectorName&gt;:Games</c>, with its own switch,
/// schedule and <c>connector_health</c> row <c>&lt;ConnectorName&gt;:&lt;game slug&gt;</c>. Observations are matched against, and
/// a complete snapshot delists, the variants of the polled game only.</para>
/// <para>Empty catalogue: while the game has no variant the connector can match (before the first catalogue import has
/// written its variants) the step requests, writes and records nothing and completes, so the call budget goes to
/// <c>CatalogueImportJob</c>. Only a connector that prepares its snapshot in steps still prepares it.</para>
/// <para>Step budget: the enumeration stops at <see cref="JobStepContext.DeadlineUtc"/>. A connector that is not a
/// complete snapshot writes what it received and stores its last resume cursor, so the next <c>/jobs/run</c> call continues
/// from there. A complete-snapshot connector whose fetch did not finish is a failed enumeration.</para>
/// <para>Failure (task ING-019 step 4): a complete-snapshot connector writes nothing; any other connector writes the
/// observations received before the failure and stores its cursor. The outcome is recorded as failed and the exception is
/// rethrown, so the runner records <c>Failed</c>. A <see cref="ConnectorPausedException"/> is recorded with its status code
/// and the step completes without rethrowing.</para>
/// <para>Prepared snapshot (decision DATA-9, task ING-060): a connector that implements
/// <see cref="ISnapshotPreparingConnector"/> must return a complete snapshot and is first asked to prepare it, with the step
/// deadline and the stored cursor. While it answers <see cref="SnapshotPreparationStatus.InProgress"/> the step fetches,
/// writes and delists nothing, records an attempt that is neither a success nor a failure with the returned cursor
/// (<see cref="IConnectorHealthRecorder.RecordInProgressAsync"/>) and returns <c>Continue</c>, so the job is due again at the
/// next call. When it answers <see cref="SnapshotPreparationStatus.Ready"/> and at least
/// <see cref="ConnectorPollingOptions.MinimumSnapshotApplySeconds"/> remain, the same step fetches the staged snapshot with
/// the returned cursor and applies it as one complete snapshot, delisting included; with less time left it stores the
/// cursor and returns <c>Continue</c>. A failed preparation is a failed poll: nothing is written, the stored cursor stays and
/// the exception is rethrown. After a successful preparation the stored cursor is the last cursor the emission returned,
/// else the preparation's, whether the emission succeeds or fails. The kill switch stops a preparation where it is. A
/// connector without the interface follows the path above unchanged. The saved state of a step is never read: the cursor in
/// <c>connector_health</c> is the only position.</para>
/// </remarks>
public sealed partial class ConnectorPollingJob(
    IMarketplaceConnector connector,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptions<ConnectorPollingOptions> pollingOptions,
    VirtualEconomyIndexDbContext databaseContext,
    IVariantMatcher variantMatcher,
    IObservationChangeWriter observationChangeWriter,
    IConnectorHealthRecorder healthRecorder,
    TimeProvider timeProvider,
    ILogger<ConnectorPollingJob> logger,
    string? gameSlug = null) : IBackgroundJob
{
    /// <summary>The summary of a step that found the connector switched off.</summary>
    public const string DisabledSummary = "disabled";

    /// <summary>The start of the summary of a step that polled nothing because the game has no variant with a market hash name yet.</summary>
    public const string NoVariantsSummaryPrefix = "skipped: no item variants yet for game";

    /// <summary>The saved state of a step that leaves a prepared snapshot for the next step; the job never reads it.</summary>
    public const string SnapshotInPreparationSavedState = "{\"snapshotInPreparation\":true}";

    /// <summary>The saved state while a pass over the requested names is under way; the position itself is the connector's resume cursor.</summary>
    public const string PassInProgressSavedState = "{\"passInProgress\":true}";

    /// <summary>The start of the summary of a step whose snapshot is still in preparation.</summary>
    public const string SnapshotInPreparationSummaryPrefix = "snapshot in preparation";

    /// <summary>The summary of a step whose snapshot is ready but too little time is left to apply it.</summary>
    public const string SnapshotReadySummary = "snapshot ready; applied at the next step";

    /// <summary>The key of the <c>connector_health</c> row and the end of the job name.</summary>
    private readonly string pollName = gameSlug is null ? connector.ConnectorName : $"{connector.ConnectorName}:{gameSlug}";

    public string Name => JobScheduleReader.ConnectorPollingJobNamePrefix + pollName;

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var connectorName = connector.ConnectorName;

        // (a) Kill switch, read at every step; a further game has its own switch as well.
        var options = connectorOptions.Get(connectorName);
        if (!options.Enabled || (gameSlug is not null && !(options.Games.TryGetValue(gameSlug, out var furtherGame) && furtherGame.Enabled)))
        {
            LogDisabled(logger, pollName);
            return JobStepResult.Completed(0, 0, DisabledSummary);
        }

        var polling = pollingOptions.Value;
        var pollStartedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
        var capabilities = connector.Capabilities;

        // (b) The game and the marketplace row.
        var game = await LoadGameAsync(connectorName, gameSlug ?? options.GameSlug ?? polling.DefaultGameSlug, cancellationToken).ConfigureAwait(false);

        // (b2) No variant to match yet: the first catalogue import has not written any, so a poll could match nothing.
        // The step ends before any request, so it leaves the call budget to CatalogueImportJob. A connector that prepares its
        // snapshot in steps prepares it all the same, because the catalogue import of its game may read the prepared file.
        var hasMatchableVariants = await HasMatchableVariantsAsync(game.Identifier, connectorName, cancellationToken).ConfigureAwait(false);
        var noVariantsResult = JobStepResult.Completed(0, 0, string.Create(CultureInfo.InvariantCulture, $"{NoVariantsSummaryPrefix} {game.Slug}"));
        if (!hasMatchableVariants && connector is not ISnapshotPreparingConnector)
        {
            LogNoVariants(logger, pollName, game.Slug);
            return noVariantsResult;
        }

        var marketplaceIdentifier = await LoadMarketplaceIdentifierAsync(connectorName, cancellationToken).ConfigureAwait(false);

        // (c) The fetch context.
        IReadOnlyList<string> requestedMarketHashNames = capabilities.RequiresItemList
            ? await LoadRequestedMarketHashNamesAsync(game.Identifier, options.MaximumItemsPerCycle, cancellationToken).ConfigureAwait(false)
            : [];
        var resumeCursor = await healthRecorder.GetResumeCursorAsync(pollName, cancellationToken).ConfigureAwait(false);
        var fetchContext = new ConnectorFetchContext(
            game.Slug,
            game.SourceGameKey ?? string.Empty,
            pollStartedAtUtc,
            requestedMarketHashNames,
            resumeCursor,
            capabilities.RequiresItemList
                ? await LoadRequestedExternalItemIdentifiersAsync(game.Identifier, marketplaceIdentifier, options.MaximumItemsPerCycle, cancellationToken).ConfigureAwait(false)
                : null);

        // (c2) A snapshot prepared in steps (decision DATA-9): prepare first; apply only in the step that finds it ready.
        var preparesSnapshot = false;
        string? preparedResumeCursor = null;
        if (connector is ISnapshotPreparingConnector preparingConnector)
        {
            var preparation = await PrepareSnapshotAsync(preparingConnector, fetchContext, context, cancellationToken).ConfigureAwait(false);
            if (preparation.StepResult is not null)
            {
                return preparation.StepResult;
            }

            if (!hasMatchableVariants)
            {
                await healthRecorder.RecordInProgressAsync(pollName, pollStartedAtUtc, preparation.ResumeCursor, cancellationToken).ConfigureAwait(false);
                LogNoVariants(logger, pollName, game.Slug);
                return noVariantsResult;
            }

            preparesSnapshot = true;
            preparedResumeCursor = preparation.ResumeCursor;
            fetchContext = fetchContext with { ResumeCursor = preparedResumeCursor };
        }

        // The match index is loaded only for a step that fetches, not for a step of a snapshot still in preparation.
        var matchIndex = await variantMatcher.LoadAsync(game.Identifier, marketplaceIdentifier, cancellationToken).ConfigureAwait(false);

        // (d) Enumerate, validate and match until the connector ends or the step budget is used up.
        var tally = new ConnectorPollTally(
            matchIndex,
            polling.UnmatchedNamesLogged,
            polling.MaximumPrices.TryGetValue(game.Slug, out var maximumPrice) ? maximumPrice : null);
        var enumeration = await EnumerateAsync(fetchContext, tally, context.DeadlineUtc, cancellationToken).ConfigureAwait(false);

        Exception? failure = enumeration.Failure;
        if (failure is null && enumeration.StoppedByStepBudget && capabilities.ReturnsCompleteSnapshot)
        {
            failure = new TimeoutException(
                $"The fetch of connector {connectorName} did not finish before the step deadline {context.DeadlineUtc:O}; "
                + "a complete snapshot that did not finish is not written.");
        }

        var paused = enumeration.Paused;
        var enumerationSucceeded = failure is null && paused is null;

        // (e) Write: a complete-snapshot connector only after a complete enumeration; any other connector always.
        var writeResult = new PollWriteResult(0, 0, 0, 0, 0);
        var writes = enumerationSucceeded || !capabilities.ReturnsCompleteSnapshot;
        if (writes)
        {
            var batch = new PollBatch(
                marketplaceIdentifier,
                game.Identifier,
                pollName,
                tally.Matched,
                IsCompleteSnapshot: capabilities.ReturnsCompleteSnapshot && enumerationSucceeded && !enumeration.StoppedByStepBudget,
                pollStartedAtUtc,
                options.RequiresReferencePrice);
            writeResult = await observationChangeWriter.WriteAsync(batch, cancellationToken).ConfigureAwait(false);
        }

        // (f) Record the outcome.
        var statusCode = paused?.StatusCode ?? StatusCodeOf(failure);
        var outcomeError = paused ?? failure;
        var outcome = new ConnectorPollOutcome(
            pollName,
            pollStartedAtUtc,
            Succeeded: enumerationSucceeded,
            statusCode,
            outcomeError is null ? null : $"{outcomeError.GetType().Name}: {outcomeError.Message}",
            tally.FetchedCount,
            tally.Matched.Count,
            tally.Unmatched.Count,
            writeResult.Changed,
            writeResult.Rejected,
            preparesSnapshot ? tally.LastResumeCursor ?? preparedResumeCursor : writes ? tally.LastResumeCursor : null);
        await healthRecorder.RecordAsync(outcome, cancellationToken).ConfigureAwait(false);

        // (g) Log.
        tally.Unmatched.Log(logger, pollName);
        if (tally.InvalidCount > 0)
        {
            LogInvalidObservations(logger, pollName, tally.InvalidCount, tally.FirstInvalidReason ?? string.Empty);
        }

        LogPoll(
            logger,
            pollName,
            enumerationSucceeded ? "succeeded" : "failed",
            tally.FetchedCount,
            tally.Matched.Count,
            tally.Unmatched.Count,
            tally.InvalidCount,
            writeResult.Changed,
            writeResult.Rejected,
            writeResult.Unconvertible,
            writeResult.Delisted,
            statusCode,
            enumeration.StoppedByStepBudget);

        if (paused is not null)
        {
            return JobStepResult.Completed(
                writeResult.Seen,
                1,
                string.Create(CultureInfo.InvariantCulture, $"paused until {paused.ResumeAtUtc:O}"));
        }

        if (failure is not null)
        {
            if (failure == enumeration.Failure)
            {
                ExceptionDispatchInfo.Capture(failure).Throw();
            }

            throw failure;
        }

        // A connector that asks name by name goes on in the same call of the runner, after the other due jobs; its cursor is stored.
        if (enumeration.StoppedByStepBudget && capabilities.RequiresItemList && tally.FetchedCount > 0)
        {
            return JobStepResult.Continue(PassInProgressSavedState, tally.FetchedCount, tally.InvalidCount, null, Summarise(tally, writeResult, enumeration.StoppedByStepBudget));
        }

        return JobStepResult.Completed(tally.FetchedCount, tally.InvalidCount, Summarise(tally, writeResult, enumeration.StoppedByStepBudget));
    }

    /// <summary>
    /// Asks a connector that prepares its snapshot in steps to prepare. Returns the step result when the step ends here
    /// (in preparation, ready with too little time left, or paused), else the cursor to fetch the ready snapshot with.
    /// </summary>
    private async Task<PreparationStep> PrepareSnapshotAsync(
        ISnapshotPreparingConnector preparingConnector,
        ConnectorFetchContext fetchContext,
        JobStepContext context,
        CancellationToken cancellationToken)
    {
        if (!preparingConnector.Capabilities.ReturnsCompleteSnapshot)
        {
            throw new InvalidOperationException(
                $"Connector {preparingConnector.ConnectorName} implements {nameof(ISnapshotPreparingConnector)} but does not return a complete snapshot; "
                + $"a connector that prepares its snapshot in steps must have {nameof(ConnectorCapabilities.ReturnsCompleteSnapshot)} true.");
        }

        SnapshotPreparation preparation;
        try
        {
            preparation = await preparingConnector.PrepareSnapshotAsync(fetchContext, context.DeadlineUtc, cancellationToken).ConfigureAwait(false);
        }
        catch (ConnectorPausedException paused)
        {
            await RecordPreparationFailureAsync(fetchContext.PollStartedAtUtc, paused, paused.StatusCode, cancellationToken).ConfigureAwait(false);
            return new PreparationStep(
                JobStepResult.Completed(0, 1, string.Create(CultureInfo.InvariantCulture, $"paused until {paused.ResumeAtUtc:O}")),
                null);
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            await RecordPreparationFailureAsync(fetchContext.PollStartedAtUtc, exception, StatusCodeOf(exception), cancellationToken).ConfigureAwait(false);
            throw;
        }

        var remainingUnits = RemainingUnits(preparation);
        if (preparation.Status == SnapshotPreparationStatus.InProgress)
        {
            await healthRecorder.RecordInProgressAsync(pollName, fetchContext.PollStartedAtUtc, preparation.ResumeCursor, cancellationToken).ConfigureAwait(false);
            LogSnapshotInPreparation(logger, pollName, preparation.Summary, preparation.CompletedUnits, preparation.TotalUnits);
            return new PreparationStep(
                JobStepResult.Continue(
                    SnapshotInPreparationSavedState,
                    0,
                    0,
                    remainingUnits,
                    string.IsNullOrWhiteSpace(preparation.Summary)
                        ? SnapshotInPreparationSummaryPrefix
                        : $"{SnapshotInPreparationSummaryPrefix}: {preparation.Summary}"),
                null);
        }

        var timeLeft = context.DeadlineUtc - timeProvider.GetUtcNow().UtcDateTime;
        if (timeLeft < TimeSpan.FromSeconds(pollingOptions.Value.MinimumSnapshotApplySeconds))
        {
            await healthRecorder.RecordInProgressAsync(pollName, fetchContext.PollStartedAtUtc, preparation.ResumeCursor, cancellationToken).ConfigureAwait(false);
            LogSnapshotReadyTooLate(logger, pollName, timeLeft.TotalSeconds);
            return new PreparationStep(JobStepResult.Continue(SnapshotInPreparationSavedState, 0, 0, remainingUnits, SnapshotReadySummary), null);
        }

        LogSnapshotReady(logger, pollName, preparation.Summary);
        return new PreparationStep(null, preparation.ResumeCursor);
    }

    /// <summary>A failed preparation is a failed poll: nothing written, no cursor (the stored one stays).</summary>
    private async Task RecordPreparationFailureAsync(
        DateTime pollStartedAtUtc,
        Exception exception,
        int? statusCode,
        CancellationToken cancellationToken)
    {
        var outcome = new ConnectorPollOutcome(
            pollName,
            pollStartedAtUtc,
            Succeeded: false,
            statusCode,
            $"{exception.GetType().Name}: {exception.Message}",
            FetchedCount: 0,
            MatchedCount: 0,
            UnmatchedCount: 0,
            ChangedCount: 0,
            RejectedCount: 0,
            ResumeCursor: null);
        await healthRecorder.RecordAsync(outcome, cancellationToken).ConfigureAwait(false);
        LogSnapshotPreparationFailed(logger, pollName, statusCode, exception.GetType().Name);
    }

    /// <summary><c>TotalUnits - CompletedUnits</c> cut to the range of <see cref="int"/>; null when the total is unknown.</summary>
    private static int? RemainingUnits(SnapshotPreparation preparation)
    {
        if (preparation.TotalUnits is not { } totalUnits)
        {
            return null;
        }

        return (int)Math.Clamp(totalUnits - preparation.CompletedUnits, 0L, int.MaxValue);
    }

    private async Task<PollEnumeration> EnumerateAsync(
        ConnectorFetchContext fetchContext,
        ConnectorPollTally tally,
        DateTime deadlineUtc,
        CancellationToken cancellationToken)
    {
        var remaining = deadlineUtc - timeProvider.GetUtcNow().UtcDateTime;
        using var deadlineSource = new CancellationTokenSource(remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero, timeProvider);
        using var linkedSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, deadlineSource.Token);

        try
        {
            await foreach (var observation in connector.FetchAsync(fetchContext, linkedSource.Token).WithCancellation(linkedSource.Token).ConfigureAwait(false))
            {
                tally.Add(observation);
                if (timeProvider.GetUtcNow().UtcDateTime >= deadlineUtc)
                {
                    return new PollEnumeration(StoppedByStepBudget: true, Failure: null, Paused: null);
                }
            }

            return new PollEnumeration(StoppedByStepBudget: false, Failure: null, Paused: null);
        }
        catch (OperationCanceledException) when (deadlineSource.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            return new PollEnumeration(StoppedByStepBudget: true, Failure: null, Paused: null);
        }
        catch (ConnectorPausedException paused)
        {
            return new PollEnumeration(StoppedByStepBudget: false, Failure: null, Paused: paused);
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            return new PollEnumeration(StoppedByStepBudget: false, Failure: exception, Paused: null);
        }
    }

    private async Task<Game> LoadGameAsync(string connectorName, string gameSlug, CancellationToken cancellationToken)
    {
        return await databaseContext.Set<Game>()
            .AsNoTracking()
            .FirstOrDefaultAsync(game => game.Slug == gameSlug, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new InvalidOperationException(
                $"No games row has the slug '{gameSlug}' named by Connectors:{connectorName}:{nameof(ConnectorOptions.GameSlug)} "
                + $"or, without it, {ConnectorPollingOptions.SectionName}:{nameof(ConnectorPollingOptions.DefaultGameSlug)}.");
    }

    /// <summary>Whether the game has a variant the connector can match: by market hash name, or by a mapping of its marketplace.</summary>
    private async Task<bool> HasMatchableVariantsAsync(short gameIdentifier, string connectorName, CancellationToken cancellationToken)
    {
        var variants = databaseContext.Set<ItemVariant>().AsNoTracking().Where(variant => variant.GameIdentifier == gameIdentifier);
        return await variants.AnyAsync(variant => variant.MarketHashName != null, cancellationToken).ConfigureAwait(false)
            || await variants.AnyAsync(
                variant => databaseContext.Set<MarketplaceVariantMapping>().Any(mapping => mapping.VariantIdentifier == variant.Identifier
                    && databaseContext.Set<Marketplace>().Any(marketplace => marketplace.Identifier == mapping.MarketplaceIdentifier && marketplace.ConnectorName == connectorName)),
                cancellationToken).ConfigureAwait(false);
    }

    private async Task<short> LoadMarketplaceIdentifierAsync(string connectorName, CancellationToken cancellationToken)
    {
        var identifiers = await databaseContext.Set<Marketplace>()
            .AsNoTracking()
            .Where(marketplace => marketplace.ConnectorName == connectorName)
            .Select(marketplace => marketplace.Identifier)
            .Take(1)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        if (identifiers.Count == 0)
        {
            throw new InvalidOperationException(
                $"No marketplaces row has the connector name '{connectorName}'. MarketplaceConfigurationSyncJob creates it from "
                + $"Marketplaces:{connectorName}; run MarketplaceConfigurationSyncJob before {JobScheduleReader.ConnectorPollingJobNamePrefix}{connectorName}.");
        }

        return identifiers[0];
    }

    /// <summary>
    /// The <paramref name="maximumItems"/> variants of the game with the highest <c>reference_prices.listed_value</c>;
    /// variants without a reference price come last, by identifier.
    /// </summary>
    private async Task<IReadOnlyList<string>> LoadRequestedMarketHashNamesAsync(short gameIdentifier, int maximumItems, CancellationToken cancellationToken)
    {
        if (maximumItems <= 0)
        {
            return [];
        }

        var query =
            from variant in databaseContext.Set<ItemVariant>().AsNoTracking()
            where variant.GameIdentifier == gameIdentifier && variant.MarketHashName != null
            join referencePrice in databaseContext.Set<ReferencePrice>().AsNoTracking()
                on variant.Identifier equals referencePrice.VariantIdentifier into referencePrices
            from referencePrice in referencePrices.DefaultIfEmpty()
            orderby referencePrice == null ? 1 : 0, referencePrice == null ? 0m : referencePrice.ListedValue descending, variant.Identifier
            select variant.MarketHashName!;

        return await query.Take(maximumItems).ToListAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// The identifiers this marketplace has for the variants of the game that have no market hash name, the most valuable first:
    /// by price times the sales of the last 24 hours, then by variant. Empty for a game that is matched by name.
    /// </summary>
    private async Task<IReadOnlyList<string>> LoadRequestedExternalItemIdentifiersAsync(short gameIdentifier, short marketplaceIdentifier, int maximumItems, CancellationToken cancellationToken)
    {
        var query =
            from mapping in databaseContext.Set<MarketplaceVariantMapping>().AsNoTracking()
            join variant in databaseContext.Set<ItemVariant>().AsNoTracking() on mapping.VariantIdentifier equals variant.Identifier
            where mapping.MarketplaceIdentifier == marketplaceIdentifier && variant.GameIdentifier == gameIdentifier && variant.MarketHashName == null
            join summary in databaseContext.Set<MarketplaceListingSummary>().AsNoTracking().Where(summary => summary.MarketplaceIdentifier == marketplaceIdentifier)
                on variant.Identifier equals summary.VariantIdentifier into summaries
            from summary in summaries.DefaultIfEmpty()
            orderby summary == null ? 0m : (summary.LowestPrice ?? 0m) * (summary.SalesCountLast24Hours ?? 0) descending, variant.Identifier
            select mapping.ExternalItemIdentifier;

        return await query.Take(Math.Max(0, maximumItems)).ToListAsync(cancellationToken).ConfigureAwait(false);
    }

    private static int? StatusCodeOf(Exception? exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is HttpRequestException { StatusCode: { } statusCode })
            {
                return (int)statusCode;
            }

            if (current is ConnectorPausedException paused)
            {
                return paused.StatusCode;
            }
        }

        return null;
    }

    private static string Summarise(ConnectorPollTally tally, PollWriteResult writeResult, bool stoppedByStepBudget)
    {
        return string.Create(
            CultureInfo.InvariantCulture,
            $"fetched={tally.FetchedCount} matched={tally.Matched.Count} unmatched={tally.Unmatched.Count} invalid={tally.InvalidCount} "
            + $"changed={writeResult.Changed} rejected={writeResult.Rejected} unconvertible={writeResult.Unconvertible} "
            + $"delisted={writeResult.Delisted} withheld={writeResult.Withheld}{(stoppedByStepBudget ? " stopped at the step deadline" : string.Empty)}");
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Connector {ConnectorName} is switched off; nothing is polled.")]
    private static partial void LogDisabled(ILogger logger, string connectorName);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Connector {ConnectorName} is not polled: game {GameSlug} has no item variants yet, so nothing could match; the catalogue import runs first")]
    private static partial void LogNoVariants(ILogger logger, string connectorName, string gameSlug);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Connector {ConnectorName} returned {InvalidCount} invalid observations, which were dropped; first reason: {FirstReason}")]
    private static partial void LogInvalidObservations(ILogger logger, string connectorName, int invalidCount, string firstReason);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Connector {ConnectorName} poll {Result}: fetched {FetchedCount}, matched {MatchedCount}, unmatched {UnmatchedCount}, "
            + "invalid {InvalidCount}, changed {ChangedCount}, rejected {RejectedCount}, unconvertible {UnconvertibleCount}, "
            + "delisted {DelistedCount}, HTTP status {StatusCode}, stopped at the step deadline {StoppedByStepBudget}")]
    private static partial void LogPoll(
        ILogger logger,
        string connectorName,
        string result,
        int fetchedCount,
        int matchedCount,
        int unmatchedCount,
        int invalidCount,
        int changedCount,
        int rejectedCount,
        int unconvertibleCount,
        int delistedCount,
        int? statusCode,
        bool stoppedByStepBudget);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Connector {ConnectorName} snapshot in preparation: {Summary} ({CompletedUnits} of {TotalUnits} units)")]
    private static partial void LogSnapshotInPreparation(ILogger logger, string connectorName, string summary, long completedUnits, long? totalUnits);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Connector {ConnectorName} snapshot is ready but only {SecondsLeft} seconds are left; it is applied at the next step")]
    private static partial void LogSnapshotReadyTooLate(ILogger logger, string connectorName, double secondsLeft);

    [LoggerMessage(Level = LogLevel.Information, Message = "Connector {ConnectorName} snapshot is ready and is applied: {Summary}")]
    private static partial void LogSnapshotReady(ILogger logger, string connectorName, string summary);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Connector {ConnectorName} snapshot preparation failed with HTTP status {StatusCode} ({ExceptionType}); nothing is written and the stored cursor stays")]
    private static partial void LogSnapshotPreparationFailed(ILogger logger, string connectorName, int? statusCode, string exceptionType);

    private sealed record PreparationStep(JobStepResult? StepResult, string? ResumeCursor);

    private sealed record PollEnumeration(bool StoppedByStepBudget, Exception? Failure, ConnectorPausedException? Paused);
}
