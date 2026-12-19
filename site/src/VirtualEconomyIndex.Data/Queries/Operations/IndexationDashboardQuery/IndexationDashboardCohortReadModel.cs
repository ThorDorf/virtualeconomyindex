using VirtualEconomyIndex.Domain.Site;

#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Operations;
#pragma warning restore IDE0130

public sealed record IndexationDashboardCohortReadModel(
    short CohortNumber,
    int SizeLimit,
    ReleaseCohortStatus Status,
    DateTime? OpenedAtUtc,
    int PageCount,
    int IndexedPageCount,
    decimal IndexedShare,
    IndexationDashboardCheckReadModel? NewestCheck);
