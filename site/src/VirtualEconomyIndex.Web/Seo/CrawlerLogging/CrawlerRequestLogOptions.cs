namespace VirtualEconomyIndex.Web.Seo.CrawlerLogging;

/// <summary>
/// The <c>CrawlerRequestLog</c> configuration section, with its defaults in <c>Configuration/Web.SeoCrawlerLogging.json</c>.
/// The crawlers it names come from the shared list <c>CrawlerLogs:Crawlers</c> (decision SEO-8).
/// </summary>
public sealed class CrawlerRequestLogOptions
{
    public const string SectionName = "CrawlerRequestLog";

    /// <summary>When false, no crawler request is measured or logged.</summary>
    public bool Enabled { get; set; } = true;
}
