using System.Net;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.Crawlers;

namespace VirtualEconomyIndex.Web.Seo.CrawlerHits;

/// <summary>
/// <see cref="ICrawlerVerifier"/> by the crawler's <c>VerificationMethod</c> of <c>CrawlerLogs:Crawlers</c>, with the results
/// held in <see cref="CrawlerVerificationCache"/>. A lookup error or timeout is <see cref="CrawlerVerificationResult.Failed"/>
/// and is not cached.
/// </summary>
public sealed class CrawlerVerifier(
    IOptions<CrawlerListOptions> crawlerList,
    CrawlerVerificationCache cache,
    ReverseDnsCrawlerVerification reverseDnsVerification,
    AddressRangeCrawlerVerification addressRangeVerification) : ICrawlerVerifier
{
    public async Task<CrawlerVerificationResult> VerifyAsync(string crawlerName, IPAddress address, bool allowLookups, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(crawlerName);
        ArgumentNullException.ThrowIfNull(address);

        if (!crawlerList.Value.Crawlers.TryGetValue(crawlerName, out var definition) || definition is null)
        {
            return CrawlerVerificationResult.Failed;
        }

        if (definition.VerificationMethod == CrawlerVerificationMethod.None)
        {
            return CrawlerVerificationResult.Verified;
        }

        if (cache.TryGet(crawlerName, address, out var cached))
        {
            return cached;
        }

        if (!allowLookups)
        {
            return CrawlerVerificationResult.NotChecked;
        }

        var attempt = definition.VerificationMethod == CrawlerVerificationMethod.ReverseDns
            ? await reverseDnsVerification.VerifyAsync(definition, address, cancellationToken)
            : await addressRangeVerification.VerifyAsync(crawlerName, definition, address, cancellationToken);
        if (attempt.IsCacheable)
        {
            cache.Set(crawlerName, address, attempt.Result);
        }

        return attempt.Result;
    }
}
