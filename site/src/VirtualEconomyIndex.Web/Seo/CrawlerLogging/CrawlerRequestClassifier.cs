using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Seo.CrawlerLogging;

/// <summary>
/// Names the crawler of a user-agent string. No verification by address or reverse DNS is done here; the name is only
/// what the user agent claims.
/// </summary>
public sealed class CrawlerRequestClassifier
{
    private readonly KeyValuePair<string, string>[] crawlers;

    public CrawlerRequestClassifier(IOptions<CrawlerRequestLogOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);

        crawlers = options.Value.Crawlers
            .OrderBy(crawler => crawler.Key, StringComparer.Ordinal)
            .ToArray();
    }

    /// <summary>Returns the first crawler name, in ordinal order of name, whose token occurs in the user agent, otherwise <c>null</c>.</summary>
    public string? Classify(string? userAgent)
    {
        if (string.IsNullOrEmpty(userAgent))
        {
            return null;
        }

        foreach (var crawler in crawlers)
        {
            if (string.IsNullOrEmpty(crawler.Value))
            {
                continue;
            }

            if (userAgent.Contains(crawler.Value, StringComparison.OrdinalIgnoreCase))
            {
                return crawler.Key;
            }
        }

        return null;
    }
}
