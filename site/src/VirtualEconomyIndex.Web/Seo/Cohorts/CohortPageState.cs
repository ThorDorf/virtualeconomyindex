using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Web.Seo.Cohorts;

/// <summary>What the <c>prune</c> sub-command checks before it returns a page to <c>NoIndex</c>.</summary>
public sealed record CohortPageState(
    string UrlPath,
    IndexState State,
    DateTime? PrunedAtUtc,
    PruneReason? PruneReason);
