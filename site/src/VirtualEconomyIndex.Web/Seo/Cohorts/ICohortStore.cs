using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Web.Seo.Cohorts;

/// <summary>
/// Reads and writes the release cohorts and the prune columns of <c>page_index_states</c> for
/// <see cref="CohortsHostCommand"/> (rule S7: the one class of this folder that uses the database context). It never sets a
/// page to <c>Indexable</c> and never writes <c>cohort_identifier</c>.
/// </summary>
public interface ICohortStore
{
    /// <summary>Every cohort, by cohort number.</summary>
    Task<IReadOnlyList<CohortSummary>> GetCohortsAsync(CancellationToken cancellationToken);

    /// <summary>
    /// The pages of an <c>Open</c> or <c>Closed</c> cohort; for a <c>Planned</c> cohort the candidates (rows that pass the
    /// data-quality rule, have no cohort and are not pruned), highest <c>release_priority</c> first, at most its size limit.
    /// <see langword="null"/> when the cohort does not exist.
    /// </summary>
    Task<IReadOnlyList<CohortPage>?> GetPagesAsync(short cohortNumber, CancellationToken cancellationToken);

    /// <summary><c>passes_check</c> of the newest <c>link_graph_reports</c> row, or <see langword="null"/> when there is none.</summary>
    Task<bool?> GetNewestLinkGraphCheckAsync(CancellationToken cancellationToken);

    /// <summary>The index state and prune columns of the page at <paramref name="urlPath"/>, or <see langword="null"/> when no row has that path.</summary>
    Task<CohortPageState?> GetPageStateAsync(string urlPath, CancellationToken cancellationToken);

    /// <summary>
    /// Sets the status of the cohort and, when <paramref name="openedAtUtc"/> has a value, its <c>opened_at_utc</c>.
    /// Returns <see langword="false"/> when the cohort does not exist.
    /// </summary>
    Task<bool> SetStatusAsync(short cohortNumber, ReleaseCohortStatus status, DateTime? openedAtUtc, CancellationToken cancellationToken);

    /// <summary>
    /// Returns an <c>Indexable</c>, unpruned page to <c>NoIndex</c>: sets <c>pruned_at_utc</c>, <c>prune_reason</c>,
    /// <c>state</c> and <c>content_changed_at_utc</c>, so the sitemap and IndexNow jobs pick the page up. Returns
    /// <see langword="false"/> when no such page exists (nothing is changed then).
    /// </summary>
    Task<bool> PrunePageAsync(string urlPath, PruneReason reason, DateTime nowUtc, CancellationToken cancellationToken);
}
