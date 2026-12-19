using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Web.Seo.Cohorts;

/// <summary>One page of a cohort, or one candidate of a planned cohort, as <c>list --pages</c> prints it.</summary>
public sealed record CohortPage(
    string UrlPath,
    PageType PageType,
    decimal? DemandScore,
    int? InboundLinkCount);
