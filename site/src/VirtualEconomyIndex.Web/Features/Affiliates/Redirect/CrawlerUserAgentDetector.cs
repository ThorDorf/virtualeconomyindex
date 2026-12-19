using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Features.Affiliates.Redirect;

/// <summary>True for a user agent that contains a token of <c>Affiliates:CrawlerUserAgentTokens</c>. The user agent is compared and forgotten.</summary>
public sealed class CrawlerUserAgentDetector(IOptions<AffiliateRedirectOptions> options)
{
    public bool IsCrawler(string? userAgent)
    {
        if (string.IsNullOrEmpty(userAgent))
        {
            return false;
        }

        return options.Value.CrawlerUserAgentTokens
            .Any(token => !string.IsNullOrWhiteSpace(token) && userAgent.Contains(token.Trim(), StringComparison.OrdinalIgnoreCase));
    }
}
