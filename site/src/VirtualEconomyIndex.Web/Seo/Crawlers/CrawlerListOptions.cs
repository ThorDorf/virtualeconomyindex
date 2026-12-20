using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Seo.Crawlers;

/// <summary>
/// The one crawler list of the site, <c>CrawlerLogs:Crawlers</c> (decision SEO-8), with its values in
/// <c>Configuration/Web.SeoCrawlers.json</c>.
/// </summary>
public sealed class CrawlerListOptions
{
    public const string SectionName = "CrawlerLogs";

    /// <summary>Crawler name to its definition.</summary>
    [MinLength(1)]
    public Dictionary<string, CrawlerDefinitionOptions> Crawlers { get; set; } = new(StringComparer.Ordinal);
}
