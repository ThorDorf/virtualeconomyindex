using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Features.Content.FrontMatter;

/// <summary>
/// The <c>Content:FrontMatter</c> configuration section: the limits of specification section 9.1. The defaults are the
/// values of the specification; a deployment overrides them by configuration (decision TECH-13).
/// </summary>
public sealed class ContentFrontMatterOptions
{
    public const string SectionName = "Content:FrontMatter";

    [Range(1, 1000)]
    public int TitleMaximumLength { get; set; } = 60;

    [Range(1, 1000)]
    public int DescriptionMinimumLength { get; set; } = 120;

    [Range(1, 1000)]
    public int DescriptionMaximumLength { get; set; } = 155;

    /// <summary>Regular expression a slug must match.</summary>
    [Required(AllowEmptyStrings = false)]
    public string SlugPattern { get; set; } = "^[a-z0-9]+(-[a-z0-9]+)*$";

    /// <summary>The exact number of takeaways of an article, a guide and an update.</summary>
    [Range(1, 20)]
    public int TakeawayCount { get; set; } = 3;

    /// <summary>The least number of sources of an article, a guide, an update and a statistics page.</summary>
    [Range(0, 100)]
    public int SourceMinimumCount { get; set; } = 2;

    [Range(1, 1000)]
    public int ShortDefinitionMaximumWords { get; set; } = 50;

    /// <summary>Text that must not remain in a published file.</summary>
    [Required(AllowEmptyStrings = false)]
    public string OwnerPlaceholderMarker { get; set; } = "[[OWNER:";
}
