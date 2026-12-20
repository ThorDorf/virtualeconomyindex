namespace VirtualEconomyIndex.Web.Seo.CrawlerHits;

/// <summary>The outcome of checking that a request comes from the crawler it names.</summary>
public enum CrawlerVerificationResult
{
    /// <summary>The request comes from the crawler, or the crawler's method is <c>None</c>.</summary>
    Verified,

    /// <summary>The check failed or could not be made; the hit is recorded as <c>Unverified</c>.</summary>
    Failed,

    /// <summary>No cached result and lookups were not allowed (the last flush); the entry is dropped.</summary>
    NotChecked,
}
