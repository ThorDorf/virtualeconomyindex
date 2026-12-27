using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Seo.StructuredData.Organization;

/// <summary>The <c>Seo:Organization</c> configuration section, with its defaults in <c>Configuration/Web.SeoOrganization.json</c>.</summary>
public sealed class OrganizationOptions
{
    public const string SectionName = "Seo:Organization";

    [Required(AllowEmptyStrings = false)]
    public string Name { get; set; } = "Virtual Economy Index";

    [Required(AllowEmptyStrings = false)]
    public string AlternateName { get; set; } = "VEI";

    [Required(AllowEmptyStrings = false)]
    public string Description { get; set; } =
        "Neutral index of virtual economies: prices, price history, marketplace comparison and named indexes for virtual items and game currencies.";

    /// <summary>A path on the public origin, starting with <c>/</c>.</summary>
    [Required(AllowEmptyStrings = false)]
    [RegularExpression(@"^/\S*$")]
    public string LogoPath { get; set; } = "/apple-touch-icon.png";

    /// <summary>Absolute URLs of the official social profiles. Empty means no <c>sameAs</c> property.</summary>
    public IList<string> SocialProfileUrls { get; set; } = [];

    /// <summary>A path on the public origin, starting with <c>/</c>, of the press page.</summary>
    [Required(AllowEmptyStrings = false)]
    [RegularExpression(@"^/\S*$")]
    public string PressPath { get; set; } = "/press/";
}
