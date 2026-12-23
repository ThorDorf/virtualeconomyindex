namespace VirtualEconomyIndex.Web.Features.Analytics;

/// <summary>
/// True for a user agent that contains a token of <c>CrawlerLogs:Crawlers:&lt;Name&gt;:UserAgentToken</c>. The user agent is
/// compared and then forgotten.
/// </summary>
public sealed class PageViewCrawlerFilter(IConfiguration configuration)
{
    public const string SectionName = "CrawlerLogs:Crawlers";
    public const string TokenKey = "UserAgentToken";

    // Read once: this is asked for every page view, and the configuration does not change while the site runs.
    private readonly string[] tokens = configuration.GetSection(SectionName)
        .GetChildren()
        .Select(crawler => crawler[TokenKey])
        .OfType<string>()
        .Where(token => token.Length > 0)
        .ToArray();

    public bool IsCrawler(string? userAgent)
    {
        return !string.IsNullOrEmpty(userAgent)
            && Array.Exists(tokens, token => userAgent.Contains(token, StringComparison.OrdinalIgnoreCase));
    }
}
