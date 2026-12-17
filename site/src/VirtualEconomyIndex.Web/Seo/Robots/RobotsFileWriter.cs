using System.Text;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Seo.Robots;

/// <summary>
/// Writes the text of <c>/robots.txt</c> (playbook section 4.5): three groups (every crawler, the retrieval crawlers, the
/// training crawlers) followed by the sitemap line. With <see cref="SeoOptions.ForceNoIndex"/> it writes a disallow-all file.
/// </summary>
public sealed class RobotsFileWriter
{
    private const string AllAgents = "*";
    private const string SitemapPath = "/sitemap.xml";
    private const string RetrievalCommentLine = "# Retrieval crawlers of artificial intelligence assistants (decision SEO-6)";
    private const string TrainingCommentLine = "# Training crawlers: allowed on public pages";
    private const string ForcedNoIndexText = "User-agent: *\nDisallow: /\n";

    /// <summary>The four parameter rules of playbook section 4.5, written after the path rules of every group.</summary>
    private static readonly string[] ParameterRuleLines =
    [
        "Disallow: /*?",
        "Allow: /*?page=",
        "Disallow: /*?page=*&",
        "Allow: /*?utm_",
    ];

    private readonly IOptions<RobotsOptions> robotsOptions;
    private readonly IOptions<SeoOptions> seoOptions;
    private readonly IAbsoluteUrlBuilder absoluteUrlBuilder;

    public RobotsFileWriter(
        IOptions<RobotsOptions> robotsOptions,
        IOptions<SeoOptions> seoOptions,
        IAbsoluteUrlBuilder absoluteUrlBuilder)
    {
        this.robotsOptions = robotsOptions;
        this.seoOptions = seoOptions;
        this.absoluteUrlBuilder = absoluteUrlBuilder;
    }

    public string Write()
    {
        var seo = seoOptions.Value;
        if (seo.ForceNoIndex)
        {
            return ForcedNoIndexText;
        }

        var robots = robotsOptions.Value;
        var builder = new StringBuilder();
        builder.Append("# ").Append(new Uri(seo.PublicOrigin).Host).Append('\n');
        WriteGroup(builder, [AllAgents], robots);

        builder.Append('\n').Append(RetrievalCommentLine).Append('\n');
        WriteGroup(builder, robots.RetrievalCrawlers, robots);

        builder.Append('\n').Append(TrainingCommentLine).Append('\n');
        WriteGroup(builder, robots.TrainingCrawlers, robots);

        builder.Append('\n');
        builder.Append("Sitemap: ").Append(absoluteUrlBuilder.Build(SitemapPath)).Append('\n');
        return builder.ToString();
    }

    private static void WriteGroup(StringBuilder builder, IEnumerable<string> userAgents, RobotsOptions robots)
    {
        foreach (var userAgent in userAgents)
        {
            builder.Append("User-agent: ").Append(userAgent).Append('\n');
        }

        foreach (var path in robots.DisallowedPaths)
        {
            builder.Append("Disallow: ").Append(path).Append('\n');
        }

        foreach (var path in robots.AllowedPaths)
        {
            builder.Append("Allow: ").Append(path).Append('\n');
        }

        foreach (var line in ParameterRuleLines)
        {
            builder.Append(line).Append('\n');
        }
    }
}
