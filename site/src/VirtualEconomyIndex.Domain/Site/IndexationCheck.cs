namespace VirtualEconomyIndex.Domain.Site;

public sealed class IndexationCheck
{
    public int Identifier { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public short CohortIdentifier { get; set; }
    public DateOnly CheckDate { get; set; }
    public IndexationCheckSourceName SourceName { get; set; }
    public int SubmittedPageCount { get; set; }
    public int IndexedPageCount { get; set; }
    public int CrawledNotIndexedPageCount { get; set; }
    public int DiscoveredNotIndexedPageCount { get; set; }
    public decimal IndexedShare { get; set; }
    public decimal CrawledNotIndexedShare { get; set; }
    public int? SpotCheckPageCount { get; set; }
    public int? SpotCheckIndexedPageCount { get; set; }
    public int CohortAgeDays { get; set; }
    public decimal? CrawlerErrorShare { get; set; }
    public int? MedianCrawlerResponseMilliseconds { get; set; }
    public bool? PassesLinkGraphCheck { get; set; }
    public bool? PassesCoreWebVitals { get; set; }
    public bool? PassesSearchEngineUpdateCheck { get; set; }
    public bool PassesAllChecks { get; set; }
    public IndexationCheckDecision Decision { get; set; }
    public string? Note { get; set; }
}
