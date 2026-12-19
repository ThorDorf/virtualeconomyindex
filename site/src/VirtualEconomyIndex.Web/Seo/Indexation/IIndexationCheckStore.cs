namespace VirtualEconomyIndex.Web.Seo.Indexation;

/// <summary>
/// Reads and writes <c>indexation_checks</c> for <see cref="IndexationImportHostCommand"/> (rule S7: the one class of this
/// folder that uses the database context).
/// </summary>
public interface IIndexationCheckStore
{
    /// <summary>The cohort with this number, or <see langword="null"/> when it does not exist.</summary>
    Task<IndexationCohortInfo?> GetCohortAsync(short cohortNumber, CancellationToken cancellationToken);

    /// <summary>The row of the cohort and date, or <see langword="null"/>.</summary>
    Task<IndexationCheckEntry?> GetAsync(short cohortIdentifier, DateOnly checkDate, CancellationToken cancellationToken);

    /// <summary>The row with the newest <c>check_date</c> of the cohort, or <see langword="null"/>.</summary>
    Task<IndexationCheckEntry?> GetNewestAsync(short cohortIdentifier, CancellationToken cancellationToken);

    /// <summary>
    /// <c>INSERT ... ON DUPLICATE KEY UPDATE</c> on <c>(cohort_identifier, check_date)</c>; <c>source_name</c> is always
    /// <c>ManualEntry</c>. <paramref name="nowUtc"/> is the creation time of a new row.
    /// </summary>
    Task UpsertManualEntryAsync(IndexationCheckEntry entry, DateTime nowUtc, CancellationToken cancellationToken);
}
