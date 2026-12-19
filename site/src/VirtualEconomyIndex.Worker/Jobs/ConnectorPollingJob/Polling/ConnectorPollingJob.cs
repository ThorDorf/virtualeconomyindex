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
/// <para>Step budget: the enumeration stops at <see cref="JobStepContext.DeadlineUtc"/>. A connector that is not a
/// complete snapshot writes what it received and stores its last resume cursor, so the next <c>/jobs/run</c> call continues
/// from there. A complete-snapshot connector whose fetch did not finish is a failed enumeration.</para>
/// <para>Failure (task ING-019 step 4): a complete-snapshot connector writes nothing; any other connector writes the
/// observations received before the failure and stores its cursor. The outcome is recorded as failed and the exception is
/// rethrown, so the runner records <c>Failed</c>. A <see cref="ConnectorPausedException"/> is recorded with its status code
/// and the step completes without rethrowing.</para>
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
    ILogger<ConnectorPollingJob> logger) : IBackgroundJob
{
    /// <summary>The summary of a step that found the connector switched off.</summary>
    public const string DisabledSummary = "disabled";

    public string Name => JobScheduleReader.ConnectorPollingJobNamePrefix + connector.ConnectorName;

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var connectorName = connector.ConnectorName;

        // (a) Kill switch, read at every step.
        if (!connectorOptions.Get(connectorName).Enabled)
        {
            LogDisabled(logger, connectorName);
            return JobStepResult.Completed(0, 0, DisabledSummary);
        }

        var options = connectorOptions.Get(connectorName);
        var polling = pollingOptions.Value;
        var pollStartedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
        var capabilities = connector.Capabilities;

        // (b) The game and the marketplace row.
        var game = await LoadGameAsync(polling.DefaultGameSlug, cancellationToken).ConfigureAwait(false);
        var marketplaceIdentifier = await LoadMarketplaceIdentifierAsync(connectorName, cancellationToken).ConfigureAwait(false);

        // (c) The fetch context.
        IReadOnlyList<string> requestedMarketHashNames = capabilities.RequiresItemList
            ? await LoadRequestedMarketHashNamesAsync(game.Identifier, options.MaximumItemsPerCycle, cancellationToken).ConfigureAwait(false)
            : [];
        var resumeCursor = await healthRecorder.GetResumeCursorAsync(connectorName, cancellationToken).ConfigureAwait(false);
        var matchIndex = await variantMatcher.LoadAsync(game.Identifier, marketplaceIdentifier, cancellationToken).ConfigureAwait(false);
        var fetchContext = new ConnectorFetchContext(
            game.Slug,
            game.SourceGameKey ?? string.Empty,
            pollStartedAtUtc,
            requestedMarketHashNames,
            resumeCursor);

        // (d) Enumerate, validate and match until the connector ends or the step budget is used up.
        var tally = new ConnectorPollTally(matchIndex, polling.UnmatchedNamesLogged);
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
                connectorName,
                tally.Matched,
                IsCompleteSnapshot: capabilities.ReturnsCompleteSnapshot && enumerationSucceeded && !enumeration.StoppedByStepBudget,
                pollStartedAtUtc);
            writeResult = await observationChangeWriter.WriteAsync(batch, cancellationToken).ConfigureAwait(false);
        }

        // (f) Record the outcome.
        var statusCode = paused?.StatusCode ?? StatusCodeOf(failure);
        var outcomeError = paused ?? failure;
        var outcome = new ConnectorPollOutcome(
            connectorName,
            pollStartedAtUtc,
            Succeeded: enumerationSucceeded,
            statusCode,
            outcomeError is null ? null : $"{outcomeError.GetType().Name}: {outcomeError.Message}",
            tally.FetchedCount,
            tally.Matched.Count,
            tally.Unmatched.Count,
            writeResult.Changed,
            writeResult.Rejected,
            writes ? tally.LastResumeCursor : null);
        await healthRecorder.RecordAsync(outcome, cancellationToken).ConfigureAwait(false);

        // (g) Log.
        tally.Unmatched.Log(logger, connectorName);
        if (tally.InvalidCount > 0)
        {
            LogInvalidObservations(logger, connectorName, tally.InvalidCount, tally.FirstInvalidReason ?? string.Empty);
        }

        LogPoll(
            logger,
            connectorName,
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

        return JobStepResult.Completed(tally.FetchedCount, tally.InvalidCount, Summarise(tally, writeResult, enumeration.StoppedByStepBudget));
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

    private async Task<Game> LoadGameAsync(string gameSlug, CancellationToken cancellationToken)
    {
        return await databaseContext.Set<Game>()
            .AsNoTracking()
            .FirstOrDefaultAsync(game => game.Slug == gameSlug, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new InvalidOperationException(
                $"No games row has the slug '{gameSlug}' named by {ConnectorPollingOptions.SectionName}:{nameof(ConnectorPollingOptions.DefaultGameSlug)}.");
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
            + $"delisted={writeResult.Delisted}{(stoppedByStepBudget ? " stopped at the step deadline" : string.Empty)}");
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Connector {ConnectorName} is switched off; nothing is polled.")]
    private static partial void LogDisabled(ILogger logger, string connectorName);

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

    private sealed record PollEnumeration(bool StoppedByStepBudget, Exception? Failure, ConnectorPausedException? Paused);
}
