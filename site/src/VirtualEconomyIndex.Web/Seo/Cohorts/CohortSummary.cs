using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Web.Seo.Cohorts;

/// <summary>One row of <c>release_cohorts</c> as the <c>list</c> sub-command prints it.</summary>
public sealed record CohortSummary(
    short CohortNumber,
    ReleaseCohortStatus Status,
    int SizeLimit,
    int PageCount,
    decimal IndexedShare,
    DateTime? OpenedAtUtc);
