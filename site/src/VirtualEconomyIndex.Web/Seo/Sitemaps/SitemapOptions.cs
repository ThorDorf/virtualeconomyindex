using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Seo.Sitemaps;

/// <summary>The <c>Sitemaps</c> configuration section, with its defaults in <c>Configuration/Web.SeoSitemaps.json</c>.</summary>
public sealed class SitemapOptions
{
    public const string SectionName = "Sitemaps";

    /// <summary>Most absolute limit of the sitemap protocol.</summary>
    public const int ProtocolMaximumUrlsPerFile = 50000;

    /// <summary>The most URLs one sitemap file may hold (decision SEO-5: 10,000).</summary>
    [Range(1, ProtocolMaximumUrlsPerFile)]
    public int MaximumUrlsPerFile { get; set; } = 10000;

    /// <summary>Assigned sitemap files whose name starts with one of these are left out, because their pages are not served yet.</summary>
    public IReadOnlyList<string> OmittedFilePrefixes { get; init; } = [];
}
