using System.ComponentModel.DataAnnotations;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Worker.Jobs.SitemapAssignmentJob;

/// <summary>The section <c>Sitemaps</c> (architecture section 8, decision SEO-5, search playbook section 4.6).</summary>
public sealed class SitemapAssignmentJobOptions
{
    public const string SectionName = "Sitemaps";

    /// <summary>The placeholder in a section name that the job replaces with the game's slug.</summary>
    public const string GamePlaceholder = "{game}";

    /// <summary><c>Sitemaps:MaximumUrlsPerFile</c>: the most pages one sitemap file holds (SEO-5, default 10,000).</summary>
    [Range(1, 50000)]
    public int MaximumUrlsPerFile { get; set; } = 10000;

    /// <summary><c>Sitemaps:AssignmentBatchSize</c>: pages read, named and written in one batch (TECH-3: at most 1,000 rows).</summary>
    [Range(1, 1000)]
    public int AssignmentBatchSize { get; set; } = 1000;

    /// <summary>
    /// <c>Sitemaps:Sections</c>: the section name of each page type, for example <c>Item</c> to <c>{game}-items</c>. The page type
    /// <c>Content</c> is not listed here; <see cref="ContentSections"/> names its sections.
    /// </summary>
    [Required]
    public Dictionary<string, string> Sections { get; set; } = [];

    /// <summary><c>Sitemaps:ContentSections</c>: the section of <c>content_pages.content_type</c> values, for example <c>Article</c> to <c>learn</c>.</summary>
    [Required]
    public Dictionary<string, string> ContentSections { get; set; } = [];

    /// <summary><c>Sitemaps:DefaultContentSection</c>: the section of a content type that <see cref="ContentSections"/> does not list.</summary>
    [Required]
    [MinLength(1)]
    public string DefaultContentSection { get; set; } = string.Empty;

    /// <summary>The error text of the first problem in the section names, or null when they are complete and well formed.</summary>
    public string? FindSectionProblem()
    {
        foreach (var pageType in Enum.GetValues<PageType>().Where(candidate => candidate != PageType.Content))
        {
            if (!Sections.TryGetValue(pageType.ToString(), out var section) || !IsWellFormed(section))
            {
                return $"Sitemaps:Sections must name a section for the page type {pageType}.";
            }
        }

        if (!IsWellFormed(DefaultContentSection) || DefaultContentSection.Contains(GamePlaceholder, StringComparison.Ordinal))
        {
            return "Sitemaps:DefaultContentSection must be a section name without a game placeholder.";
        }

        return ContentSections.Values.Any(section => !IsWellFormed(section) || section.Contains(GamePlaceholder, StringComparison.Ordinal))
            ? "Sitemaps:ContentSections must hold section names without a game placeholder."
            : null;
    }

    private static bool IsWellFormed(string? section)
    {
        if (string.IsNullOrWhiteSpace(section))
        {
            return false;
        }

        var withoutPlaceholder = section.Replace(GamePlaceholder, "game", StringComparison.Ordinal);
        return withoutPlaceholder.All(character => character is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '-');
    }
}
