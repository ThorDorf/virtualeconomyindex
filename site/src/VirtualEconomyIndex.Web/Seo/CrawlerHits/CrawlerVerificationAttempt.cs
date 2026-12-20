namespace VirtualEconomyIndex.Web.Seo.CrawlerHits;

/// <summary>The result of one verification and whether it may be cached (a lookup error or timeout may not).</summary>
public readonly record struct CrawlerVerificationAttempt(CrawlerVerificationResult Result, bool IsCacheable)
{
    public static CrawlerVerificationAttempt Verified { get; } = new(CrawlerVerificationResult.Verified, true);

    public static CrawlerVerificationAttempt Rejected { get; } = new(CrawlerVerificationResult.Failed, true);

    public static CrawlerVerificationAttempt LookupFailed { get; } = new(CrawlerVerificationResult.Failed, false);
}
