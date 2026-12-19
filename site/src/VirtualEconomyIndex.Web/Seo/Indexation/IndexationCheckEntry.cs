using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Web.Seo.Indexation;

/// <summary>One row of <c>indexation_checks</c> without its identifier and creation time (data model section 2.4).</summary>
public sealed record IndexationCheckEntry(
    short CohortIdentifier,
    DateOnly CheckDate,
    IndexationCheckSourceName SourceName,
    int SubmittedPageCount,
    int IndexedPageCount,
    int CrawledNotIndexedPageCount,
    int DiscoveredNotIndexedPageCount,
    decimal IndexedShare,
    decimal CrawledNotIndexedShare,
    int? SpotCheckPageCount,
    int? SpotCheckIndexedPageCount,
    int CohortAgeDays,
    decimal? CrawlerErrorShare,
    int? MedianCrawlerResponseMilliseconds,
    bool? PassesLinkGraphCheck,
    bool? PassesCoreWebVitals,
    bool? PassesSearchEngineUpdateCheck,
    bool PassesAllChecks,
    IndexationCheckDecision Decision,
    string? Note);
