using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Seo.Crawlers;

/// <summary>
/// Names the crawler of a user-agent string from <c>CrawlerLogs:Crawlers</c>. Nothing is verified here; the name is only
/// what the user agent claims.
/// </summary>
public sealed class CrawlerUserAgentClassifier
{
    private readonly KeyValuePair<string, string>[] crawlers;

    public CrawlerUserAgentClassifier(IOptions<CrawlerListOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);

        crawlers = options.Value.Crawlers
            .Where(crawler => crawler.Value is not null && !string.IsNullOrEmpty(crawler.Value.UserAgentToken))
            .Select(crawler => new KeyValuePair<string, string>(crawler.Key, crawler.Value.UserAgentToken))
            .OrderBy(crawler => crawler.Key, StringComparer.Ordinal)
            .ToArray();
    }

    /// <summary>
    /// Returns the first crawler name, in ordinal order of name, whose token occurs in the user agent (ordinal, ignoring
    /// case), otherwise <c>null</c>. A null or empty user agent gives <c>null</c>.
    /// </summary>
    public string? Classify(string? userAgent)
    {
        if (string.IsNullOrEmpty(userAgent))
        {
            return null;
        }

        foreach (var crawler in crawlers)
        {
            if (userAgent.Contains(crawler.Value, StringComparison.OrdinalIgnoreCase))
            {
                return crawler.Key;
            }
        }

        return null;
    }
}
