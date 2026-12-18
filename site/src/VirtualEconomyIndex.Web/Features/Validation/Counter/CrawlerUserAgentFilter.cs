namespace VirtualEconomyIndex.Web.Features.Validation.Counter;

/// <summary>
/// True for a user agent that contains a token of <c>CrawlerLogs:Crawlers:&lt;Name&gt;:UserAgentToken</c>. The user agent is
/// compared and then forgotten.
/// </summary>
public sealed class CrawlerUserAgentFilter(IConfiguration configuration)
{
    public bool IsCrawler(string? userAgent)
    {
        if (string.IsNullOrEmpty(userAgent))
        {
            return false;
        }

        foreach (var crawler in configuration.GetSection("CrawlerLogs:Crawlers").GetChildren())
        {
            var token = crawler["UserAgentToken"];
            if (!string.IsNullOrEmpty(token) && userAgent.Contains(token, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
