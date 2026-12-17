namespace VirtualEconomyIndex.Domain.Site;

public sealed class CrawlerHitsDaily
{
    public DateOnly HitDate { get; set; }
    public string CrawlerName { get; set; } = string.Empty;
    public string PageType { get; set; } = string.Empty;
    public short StatusCode { get; set; }
    public int RequestCount { get; set; }
    public int MedianResponseMilliseconds { get; set; }
    public int Percentile95ResponseMilliseconds { get; set; }
    public long ResponseBytes { get; set; }
}
