namespace VirtualEconomyIndex.Web.Features.Analytics;

/// <summary>
/// True for a user agent that contains a token of <c>CrawlerLogs:Crawlers:&lt;Name&gt;:UserAgentToken</c>. The user agent is
/// compared and then forgotten.
/// </summary>
public sealed class PageViewCrawlerFilter(IConfiguration configuration)
{
    public const string SectionName = "CrawlerLogs:Crawlers";
    public const string TokenKey = "UserAgentToken";

    public bool IsCrawler(string? userAgent)
    {
        if (string.IsNullOrEmpty(userAgent))
        {
            return false;
        }

        foreach (var crawler in configuration.GetSection(SectionName).GetChildren())
        {
            var token = crawler[TokenKey];
            if (!string.IsNullOrEmpty(token) && userAgent.Contains(token, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
