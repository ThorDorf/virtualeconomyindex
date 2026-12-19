using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Seo.CrawlerLogging;

/// <summary>The <c>CrawlerRequestLog</c> configuration section, with its defaults in <c>Configuration/Web.SeoCrawlerLogging.json</c>.</summary>
public sealed class CrawlerRequestLogOptions
{
    public const string SectionName = "CrawlerRequestLog";

    /// <summary>When false, no crawler request is measured or logged.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Crawler name to user-agent token. A request is classified by the first name, in ordinal order, whose token it contains.</summary>
    [MinLength(1)]
    public Dictionary<string, string> Crawlers { get; set; } = [];
}
