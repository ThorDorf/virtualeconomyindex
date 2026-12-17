using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Seo.Robots;

/// <summary>The <c>Robots</c> configuration section, with its defaults in <c>Configuration/Web.SeoRobots.json</c>.</summary>
public sealed class RobotsOptions
{
    public const string SectionName = "Robots";

    /// <summary>Paths disallowed for every crawler group, written as one <c>Disallow:</c> line each.</summary>
    [MinLength(1)]
    public List<string> DisallowedPaths { get; set; } = [];

    /// <summary>Paths allowed inside a disallowed area, written as <c>Allow:</c> lines after the <c>Disallow:</c> lines.</summary>
    public List<string> AllowedPaths { get; set; } = [];

    /// <summary>User-agent tokens of the retrieval crawlers of artificial intelligence assistants (decision SEO-6).</summary>
    [MinLength(1)]
    public List<string> RetrievalCrawlers { get; set; } = [];

    /// <summary>User-agent tokens of the training crawlers (decision SEO-6).</summary>
    [MinLength(1)]
    public List<string> TrainingCrawlers { get; set; } = [];
}
