using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Seo.Cohorts;

namespace VirtualEconomyIndex.Web.Tests.Seo.Cohorts;

/// <summary>An in-memory <see cref="ICohortStore"/> that records every write.</summary>
internal sealed class FakeCohortStore : ICohortStore
{
    public List<CohortSummary> Cohorts { get; } =
    [
        new(1, ReleaseCohortStatus.Open, 300, 20, 0.6m, new DateTime(2026, 12, 18, 12, 0, 0, DateTimeKind.Utc)),
        new(2, ReleaseCohortStatus.Planned, 1500, 0, 0m, null),
        new(3, ReleaseCohortStatus.Planned, 5000, 0, 0m, null),
    ];

    public Dictionary<short, IReadOnlyList<CohortPage>> Pages { get; } = [];

    public Dictionary<string, CohortPageState> PageStates { get; } = new(StringComparer.Ordinal);

    public bool? NewestLinkGraphCheck { get; set; } = true;

    public List<(short CohortNumber, ReleaseCohortStatus Status, DateTime? OpenedAtUtc)> StatusChanges { get; } = [];

    public List<(string UrlPath, PruneReason Reason, DateTime NowUtc)> Prunes { get; } = [];

    public int WriteCount => StatusChanges.Count + Prunes.Count;

    public Task<IReadOnlyList<CohortSummary>> GetCohortsAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<CohortSummary>>(Cohorts.ToList());

    public Task<IReadOnlyList<CohortPage>?> GetPagesAsync(short cohortNumber, CancellationToken cancellationToken) =>
        Task.FromResult(Pages.TryGetValue(cohortNumber, out var pages) ? pages : null);

    public Task<bool?> GetNewestLinkGraphCheckAsync(CancellationToken cancellationToken) => Task.FromResult(NewestLinkGraphCheck);

    public Task<CohortPageState?> GetPageStateAsync(string urlPath, CancellationToken cancellationToken) =>
        Task.FromResult(PageStates.TryGetValue(urlPath, out var state) ? state : null);

    public Task<bool> SetStatusAsync(short cohortNumber, ReleaseCohortStatus status, DateTime? openedAtUtc, CancellationToken cancellationToken)
    {
        StatusChanges.Add((cohortNumber, status, openedAtUtc));
        return Task.FromResult(Cohorts.Any(cohort => cohort.CohortNumber == cohortNumber));
    }

    public Task<bool> PrunePageAsync(string urlPath, PruneReason reason, DateTime nowUtc, CancellationToken cancellationToken)
    {
        Prunes.Add((urlPath, reason, nowUtc));
        return Task.FromResult(PageStates.ContainsKey(urlPath));
    }
}
