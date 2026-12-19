using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Seo.LinkModules;

/// <summary>The <c>LinkModules</c> configuration section, with its values in <c>Configuration/Web.SeoLinkModules.json</c>.</summary>
public sealed class LinkModuleOptions : IValidatableObject
{
    public const string SectionName = "LinkModules";

    /// <summary>A module with fewer candidates than this is omitted.</summary>
    [Range(1, int.MaxValue)]
    public int MinimumCandidates { get; set; }

    /// <summary>The most glossary links one page carries.</summary>
    [Range(0, int.MaxValue)]
    public int MaximumGlossaryLinksPerPage { get; set; }

    /// <summary>Anchor texts that are refused, compared case-insensitively.</summary>
    public List<string> ForbiddenAnchorTexts { get; set; } = [];

    /// <summary>The most entries a counted module holds, keyed <c>&lt;PageType&gt;:&lt;ModuleName&gt;</c>. A module without an entry is not cut.</summary>
    public Dictionary<string, int> Maximums { get; set; } = new(StringComparer.Ordinal);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        foreach (KeyValuePair<string, int> maximum in Maximums)
        {
            if (maximum.Value < 1)
            {
                yield return new ValidationResult($"The maximum of module '{maximum.Key}' must be at least 1.", [nameof(Maximums)]);
            }
        }
    }
}
