using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Features.Content.ShortCodes;

/// <summary>The <c>Content:ShortCodes</c> configuration section (fragment <c>Configuration/Web.ContentShortCodes.json</c>).</summary>
public sealed class ShortCodeOptions
{
    public const string SectionName = "Content:ShortCodes";

    /// <summary>Every short code name of <c>content/README.md</c> section 4, plus <c>cookie-register</c> and <c>user-agent</c>.</summary>
    [Required]
    [MinLength(1)]
    public List<string> KnownNames { get; set; } = [];
}
