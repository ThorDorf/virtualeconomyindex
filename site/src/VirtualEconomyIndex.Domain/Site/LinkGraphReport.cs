namespace VirtualEconomyIndex.Domain.Site;

public sealed class LinkGraphReport
{
    public DateOnly ReportDate { get; set; }
    public int CrawledPageCount { get; set; }
    public int IndexablePageCount { get; set; }
    public int PagesBelowMinimumInboundLinksCount { get; set; }
    public int PagesBeyondMaximumClickDepthCount { get; set; }
    public int LinksToHiddenPagesCount { get; set; }
    public int LinksToRedirectsCount { get; set; }
    public int LinksToMissingPagesCount { get; set; }
    public int UnlinkedSitemapUrlCount { get; set; }
    public bool PassesCheck { get; set; }
    public DateTime CalculatedAtUtc { get; set; }
}
