namespace VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJobCohortRelease;

/// <summary>The reads and writes of <see cref="CohortReleaseStep"/>. No write changes a <c>cohort_identifier</c> that is set.</summary>
public interface ICohortReleaseStore
{
    Task<IReadOnlyList<CohortRow>> ReadCohortsAsync(CancellationToken cancellationToken);

    /// <summary>The newest <c>indexation_checks</c> row of every cohort that has one.</summary>
    Task<IReadOnlyList<CohortCheck>> ReadNewestChecksAsync(CancellationToken cancellationToken);

    /// <summary>Closes the full cohort (when there is one) and opens the next in one transaction.</summary>
    Task ApplyOpeningAsync(CohortOpening opening, DateTime nowUtc, CancellationToken cancellationToken);

    /// <summary>Game updates published from <paramref name="publishedFromUtc"/> to <paramref name="nowUtc"/>, oldest first, without ignored ones.</summary>
    Task<IReadOnlyList<int>> ReadReleasesAsync(DateTime publishedFromUtc, DateTime nowUtc, CancellationToken cancellationToken);

    /// <summary>
    /// Adds the pages of one game update that have no cohort to the open cohort, highest <c>release_priority</c> first, until
    /// <paramref name="maximumPages"/> pages carry the update. <c>page_count</c> is unchanged. Returns the pages added.
    /// </summary>
    Task<int> AdmitReleaseDayPagesAsync(int gameUpdateIdentifier, short cohortIdentifier, int maximumPages, DateTime nowUtc, CancellationToken cancellationToken);

    /// <summary>The pages of the cohort per page type, without release-day pages.</summary>
    Task<IReadOnlyDictionary<string, int>> ReadAdmittedByTypeAsync(short cohortIdentifier, CancellationToken cancellationToken);

    /// <summary>The next candidates of <paramref name="pageTypes"/> in order of entry.</summary>
    Task<IReadOnlyList<CohortCandidate>> ReadCandidatesAsync(
        IReadOnlyList<string> pageTypes,
        int minimumInboundLinks,
        decimal variantMinimumMedianPrice,
        DateOnly medianFromDate,
        DateOnly today,
        int limit,
        CancellationToken cancellationToken);

    /// <summary>Gives the pages the cohort and raises its <c>page_count</c> in one transaction. Returns the pages added.</summary>
    Task<int> AdmitAsync(short cohortIdentifier, IReadOnlyList<int> pageIdentifiers, DateTime nowUtc, CancellationToken cancellationToken);
}
