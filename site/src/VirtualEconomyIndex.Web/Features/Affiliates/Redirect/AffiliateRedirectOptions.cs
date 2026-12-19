namespace VirtualEconomyIndex.Web.Features.Affiliates.Redirect;

/// <summary>The <c>Affiliates</c> keys of the outbound redirect, with their defaults in <c>Configuration/Web.AffiliateRedirect.json</c>.</summary>
public sealed class AffiliateRedirectOptions
{
    public const string SectionName = "Affiliates";

    /// <summary>
    /// A request whose user agent contains one of these tokens (compared without regard to case) is redirected but not logged
    /// (plan section 5.2 rule 4).
    /// </summary>
    public List<string> CrawlerUserAgentTokens { get; set; } = [];
}
