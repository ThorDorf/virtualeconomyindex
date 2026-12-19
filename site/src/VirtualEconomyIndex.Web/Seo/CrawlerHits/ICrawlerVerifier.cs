using System.Net;

namespace VirtualEconomyIndex.Web.Seo.CrawlerHits;

/// <summary>Checks that a request comes from the crawler its user agent names (architecture section 9.7, item 2 (b)).</summary>
public interface ICrawlerVerifier
{
    /// <summary>
    /// Verifies the pair by the crawler's <c>VerificationMethod</c>, answering from the cache when it can. With
    /// <paramref name="allowLookups"/> false no lookup or download is made and an uncached pair is
    /// <see cref="CrawlerVerificationResult.NotChecked"/>.
    /// </summary>
    Task<CrawlerVerificationResult> VerifyAsync(string crawlerName, IPAddress address, bool allowLookups, CancellationToken cancellationToken);
}
