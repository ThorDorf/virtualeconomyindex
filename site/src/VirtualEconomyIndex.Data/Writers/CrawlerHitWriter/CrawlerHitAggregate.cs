#pragma warning disable IDE0130 // Namespace is the project plus the area folder only (task convention 1).
namespace VirtualEconomyIndex.Data.Writers;
#pragma warning restore IDE0130

/// <summary>
/// The crawler requests of one flush for one key of <c>crawler_hits_daily</c> (data model section 2.4). It has no field for a
/// client address, a user agent string or a query string, so none can be stored (decision SEO-8).
/// </summary>
/// <param name="HitDate">The Coordinated Universal Time date of the requests.</param>
/// <param name="CrawlerName">The key under <c>CrawlerLogs:Crawlers</c>, or <c>Unverified</c>; at most 50 characters.</param>
/// <param name="PageType">The page type of <c>page_index_states</c>, or <c>Other</c>; at most 32 characters.</param>
/// <param name="StatusCode">The HTTP status code of the responses.</param>
/// <param name="RequestCount">The number of requests in this flush.</param>
/// <param name="MedianResponseMilliseconds">The median response time of this flush.</param>
/// <param name="Percentile95ResponseMilliseconds">The 95th percentile (nearest rank) of the response times of this flush.</param>
/// <param name="ResponseBytes">The bytes written to the response bodies in this flush.</param>
public sealed record CrawlerHitAggregate(
    DateOnly HitDate,
    string CrawlerName,
    string PageType,
    short StatusCode,
    int RequestCount,
    int MedianResponseMilliseconds,
    int Percentile95ResponseMilliseconds,
    long ResponseBytes);
