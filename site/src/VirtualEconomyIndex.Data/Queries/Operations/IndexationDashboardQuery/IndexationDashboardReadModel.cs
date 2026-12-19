#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Operations;
#pragma warning restore IDE0130

/// <summary>The owner's weekly indexation dashboard.</summary>
/// <param name="Cohorts">Every release cohort by cohort number.</param>
/// <param name="NewestLinkGraphReport">The newest nightly link report, or <c>null</c> when none exists.</param>
/// <param name="CrawlerHits">Requests per crawler name and status code of the last 7 and 30 days, ending yesterday.</param>
/// <param name="IndexablePageCount">Pages in state <c>Indexable</c>.</param>
/// <param name="IndexablePagesCrawledIn30Days">Indexable pages whose last verified crawl is within 30 days.</param>
/// <param name="CrawledShare">Crawled share of the indexable pages to 4 decimals; <c>null</c> when no page is indexable.</param>
public sealed record IndexationDashboardReadModel(
    IReadOnlyList<IndexationDashboardCohortReadModel> Cohorts,
    IndexationDashboardLinkGraphReportReadModel? NewestLinkGraphReport,
    IReadOnlyList<IndexationDashboardCrawlerHitReadModel> CrawlerHits,
    int IndexablePageCount,
    int IndexablePagesCrawledIn30Days,
    decimal? CrawledShare);
