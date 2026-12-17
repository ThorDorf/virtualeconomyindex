namespace VirtualEconomyIndex.Domain.Site;

public sealed class PageIndexState
{
    public int Identifier { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public PageType PageType { get; set; }
    public short? GameIdentifier { get; set; }
    public int? EntityIdentifier { get; set; }
    public string UrlPath { get; set; } = string.Empty;
    public IndexState State { get; set; }
    public bool PassesDataQuality { get; set; }
    public string? DataQualityReason { get; set; }
    public int ReleasePriority { get; set; }
    public decimal? DemandScore { get; set; }
    public DateTime? DemandScoreCalculatedAtUtc { get; set; }
    public int? GameUpdateIdentifier { get; set; }
    public short? CohortIdentifier { get; set; }
    public DateTime? ReleasedAtUtc { get; set; }
    public string? SitemapFileName { get; set; }
    public DateTime ContentChangedAtUtc { get; set; }
    public DateTime? IndexNowSubmittedAtUtc { get; set; }
    public string? SearchEngineCoverageState { get; set; }
    public bool? SearchEngineIsIndexed { get; set; }
    public DateTime? SearchEngineCheckedAtUtc { get; set; }
    public DateTime? SearchEngineFirstIndexedAtUtc { get; set; }
    public int? SearchImpressionsLast90Days { get; set; }
    public int? SearchImpressionsLast180Days { get; set; }
    public int? SearchClicksLast180Days { get; set; }
    public DateTime? SearchPerformanceImportedAtUtc { get; set; }
    public int? InboundLinkCount { get; set; }
    public byte? ClickDepth { get; set; }
    public DateTime? LinksCheckedAtUtc { get; set; }
    public DateTime? LastCrawledAtUtc { get; set; }
    public DateOnly? DataQualityFailedSinceDate { get; set; }
    public DateTime? PrunedAtUtc { get; set; }
    public PruneReason? PruneReason { get; set; }
    public ReleaseCohort? Cohort { get; set; }
}
