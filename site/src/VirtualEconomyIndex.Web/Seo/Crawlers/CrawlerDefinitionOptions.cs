using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Seo.Crawlers;

/// <summary>One crawler of <c>CrawlerLogs:Crawlers:&lt;CrawlerName&gt;</c> (architecture section 8).</summary>
public sealed class CrawlerDefinitionOptions
{
    /// <summary>The text whose occurrence in a user agent names this crawler (ordinal, ignoring case).</summary>
    [Required]
    public string UserAgentToken { get; set; } = string.Empty;

    /// <summary>How a request that names this crawler is verified.</summary>
    public CrawlerVerificationMethod VerificationMethod { get; set; } = CrawlerVerificationMethod.None;

    /// <summary>For <see cref="CrawlerVerificationMethod.ReverseDns"/>: the host name endings, with their leading dot.</summary>
    public List<string> HostNameSuffixes { get; set; } = [];

    /// <summary>For <see cref="CrawlerVerificationMethod.AddressRanges"/>: the absolute HTTPS address of the vendor's JSON list.</summary>
    public string? AddressRangesUrl { get; set; }
}
