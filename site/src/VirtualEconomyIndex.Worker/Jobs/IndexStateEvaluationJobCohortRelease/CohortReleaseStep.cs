using System.Globalization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob;

namespace VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJobCohortRelease;

/// <summary>
/// Step 300 of <c>IndexStateEvaluationJob</c>, after data quality and before states (task ING-050, SEO-2): opens the cohort that is
/// due, adds the pages of recent game updates outside the cohort size, and fills the open cohort in the order of
/// <c>release_priority</c>. Membership, once given, never changes. A call of <see cref="ExecuteBatchAsync"/> either opens and
/// admits release-day pages (position null) or gives one batch of pages a cohort (position <c>Fill</c>); a full cohort leads back
/// to the opening, so the next cohort fills in the same run. Nothing needs a cursor, because an admitted page is no candidate any more.
/// </summary>
internal sealed partial class CohortReleaseStep(
    ICohortReleaseStore store,
    IOptions<CohortReleaseOptions> options,
    IndexStateEvaluationSharedThresholds thresholds,
    ILogger<CohortReleaseStep> logger) : IIndexStateEvaluationStep
{
    internal const string FillPosition = "Fill";

    public int Order => 300;

    public async Task<IndexStateStepBatch> ExecuteBatchAsync(DateTime nowUtc, string? position, CancellationToken cancellationToken)
    {
        if (options.Value.Paused)
        {
            LogPaused(logger);
            return new IndexStateStepBatch(0, null);
        }

        return position == FillPosition
            ? await FillAsync(nowUtc, cancellationToken).ConfigureAwait(false)
            : await OpenAndAdmitReleasesAsync(nowUtc, cancellationToken).ConfigureAwait(false);
    }

    private async Task<IndexStateStepBatch> OpenAndAdmitReleasesAsync(DateTime nowUtc, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var changed = 0;
        var sequence = CohortReleaseRules.Sequence(await store.ReadCohortsAsync(cancellationToken).ConfigureAwait(false));
        IReadOnlyList<CohortCheck> checks = settings.Cohorts.RequireIndexationThreshold
            ? await store.ReadNewestChecksAsync(cancellationToken).ConfigureAwait(false)
            : [];
        var opening = CohortReleaseRules.FindOpening(sequence, checks, settings.OpenFirstCohort, settings.Cohorts.RequireIndexationThreshold);
        if (opening is not null)
        {
            await store.ApplyOpeningAsync(opening, nowUtc, cancellationToken).ConfigureAwait(false);
            LogOpened(logger, opening.Open.CohortNumber, opening.Close?.CohortNumber);
            changed++;
        }

        var open = opening?.Open ?? OpenCohort(sequence);
        if (open is null)
        {
            LogNoOpenCohort(logger);
            return new IndexStateStepBatch(changed, null);
        }

        foreach (var release in await store.ReadReleasesAsync(nowUtc.AddDays(-settings.ReleaseDayWindowDays), nowUtc, cancellationToken).ConfigureAwait(false))
        {
            var added = await store.AdmitReleaseDayPagesAsync(release, open.Identifier, settings.MaximumReleaseDayPages, nowUtc, cancellationToken).ConfigureAwait(false);
            if (added > 0)
            {
                LogReleaseDay(logger, added, release, open.CohortNumber);
                changed += added;
            }
        }

        return new IndexStateStepBatch(changed, FillPosition);
    }

    private async Task<IndexStateStepBatch> FillAsync(DateTime nowUtc, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var open = OpenCohort(CohortReleaseRules.Sequence(await store.ReadCohortsAsync(cancellationToken).ConfigureAwait(false)));
        if (open is null || open.IsFull)
        {
            return new IndexStateStepBatch(0, null);
        }

        var today = DateOnly.FromDateTime(nowUtc);
        var admittedByType = await store.ReadAdmittedByTypeAsync(open.Identifier, cancellationToken).ConfigureAwait(false);
        var candidates = await store.ReadCandidatesAsync(
            CohortReleaseRules.OpenPageTypes(open, admittedByType, settings),
            thresholds.MinimumInboundLinks,
            settings.VariantMinimumMedianPrice,
            today.AddDays(-settings.VariantMedianPriceDays),
            today,
            settings.CohortFillBatchSize,
            cancellationToken).ConfigureAwait(false);
        var admitted = CohortReleaseRules.Admit(open, candidates, admittedByType, settings);
        if (admitted.Count == 0)
        {
            return new IndexStateStepBatch(0, null);
        }

        var added = await store.AdmitAsync(open.Identifier, [.. admitted.Select(candidate => candidate.PageIdentifier)], nowUtc, cancellationToken).ConfigureAwait(false);
        var pageCount = open.PageCount + added;
        var perType = string.Join(", ", admitted.GroupBy(candidate => candidate.PageType, StringComparer.Ordinal)
            .Select(group => string.Create(CultureInfo.InvariantCulture, $"{group.Key} {group.Count()}")));
        LogFilled(logger, open.CohortNumber, pageCount, open.SizeLimit, perType);

        if (pageCount >= open.SizeLimit)
        {
            // Back to the opening, which closes this cohort and opens the next when that is allowed.
            return new IndexStateStepBatch(added, string.Empty);
        }

        return new IndexStateStepBatch(added, added > 0 && candidates.Count == settings.CohortFillBatchSize ? FillPosition : null);
    }

    private static CohortRow? OpenCohort(IReadOnlyList<CohortRow> sequence) =>
        sequence.FirstOrDefault(cohort => cohort.Status == ReleaseCohortStatus.Open);

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "Cohort release is paused.")]
    private static partial void LogPaused(ILogger logger);

    [LoggerMessage(EventId = 2, Level = LogLevel.Information, Message = "Cohort {OpenedCohort} opened; closed cohort: {ClosedCohort}.")]
    private static partial void LogOpened(ILogger logger, short openedCohort, short? closedCohort);

    [LoggerMessage(EventId = 3, Level = LogLevel.Information, Message = "No cohort is open; no page is released.")]
    private static partial void LogNoOpenCohort(ILogger logger);

    [LoggerMessage(EventId = 4, Level = LogLevel.Information, Message = "{PageCount} release-day pages of game update {GameUpdate} added to cohort {Cohort}.")]
    private static partial void LogReleaseDay(ILogger logger, int pageCount, int gameUpdate, short cohort);

    [LoggerMessage(EventId = 5, Level = LogLevel.Information, Message = "Cohort {Cohort} holds {PageCount} of {SizeLimit} pages; admitted: {AdmittedPerType}.")]
    private static partial void LogFilled(ILogger logger, short cohort, int pageCount, int sizeLimit, string admittedPerType);
}
