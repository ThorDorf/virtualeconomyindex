using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Seo.Indexation;

namespace VirtualEconomyIndex.Web.Tests.Seo.Indexation;

/// <summary>An in-memory <see cref="IIndexationCheckStore"/> that records every write.</summary>
internal sealed class FakeIndexationCheckStore : IIndexationCheckStore
{
    public List<IndexationCohortInfo> Cohorts { get; } =
    [
        new(1, 1, ReleaseCohortStatus.Open, new DateTime(2026, 12, 7, 12, 0, 0, DateTimeKind.Utc)),
        new(2, 2, ReleaseCohortStatus.Planned, null),
    ];

    public List<IndexationCheckEntry> Rows { get; } = [];

    public List<(IndexationCheckEntry Entry, DateTime NowUtc)> Writes { get; } = [];

    public Task<IndexationCohortInfo?> GetCohortAsync(short cohortNumber, CancellationToken cancellationToken) =>
        Task.FromResult(Cohorts.FirstOrDefault(cohort => cohort.CohortNumber == cohortNumber));

    public Task<IndexationCheckEntry?> GetAsync(short cohortIdentifier, DateOnly checkDate, CancellationToken cancellationToken) =>
        Task.FromResult(Rows.FirstOrDefault(row => row.CohortIdentifier == cohortIdentifier && row.CheckDate == checkDate));

    public Task<IndexationCheckEntry?> GetNewestAsync(short cohortIdentifier, CancellationToken cancellationToken) =>
        Task.FromResult(Rows.Where(row => row.CohortIdentifier == cohortIdentifier).OrderByDescending(row => row.CheckDate).FirstOrDefault());

    public Task UpsertManualEntryAsync(IndexationCheckEntry entry, DateTime nowUtc, CancellationToken cancellationToken)
    {
        Writes.Add((entry, nowUtc));
        return Task.CompletedTask;
    }
}
