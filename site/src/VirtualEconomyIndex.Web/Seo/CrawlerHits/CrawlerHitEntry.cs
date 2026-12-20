using System.Net;

namespace VirtualEconomyIndex.Web.Seo.CrawlerHits;

/// <summary>
/// One crawler request, held in memory until the next flush. The client address never leaves process memory (architecture
/// section 9.7, item 4); it is null only when the server gives no address.
/// </summary>
/// <param name="RequestedAtUtc">The time the request started, in Coordinated Universal Time.</param>
/// <param name="CrawlerName">The name the user agent claims, a key of <c>CrawlerLogs:Crawlers</c>.</param>
/// <param name="ClientAddress">The address of the client.</param>
/// <param name="Path">The path without query string.</param>
/// <param name="StatusCode">The final status code; 500 when the pipeline threw.</param>
/// <param name="ElapsedMilliseconds">The time spent in the rest of the pipeline.</param>
/// <param name="ResponseBytes">The bytes the application wrote to the response body.</param>
public sealed record CrawlerHitEntry(
    DateTime RequestedAtUtc,
    string CrawlerName,
    IPAddress? ClientAddress,
    string Path,
    int StatusCode,
    int ElapsedMilliseconds,
    long ResponseBytes);
