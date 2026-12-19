using VirtualEconomyIndex.Domain.Site;

#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Operations;
#pragma warning restore IDE0130

public sealed record IndexationDashboardCheckReadModel(
    int Identifier,
    DateTime CreatedAtUtc,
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
