using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Web.Seo.Indexation;

/// <summary>The columns of <c>release_cohorts</c> that the import needs.</summary>
public sealed record IndexationCohortInfo(short Identifier, short CohortNumber, ReleaseCohortStatus Status, DateTime? OpenedAtUtc);
