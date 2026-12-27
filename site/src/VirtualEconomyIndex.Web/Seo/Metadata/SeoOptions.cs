using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Seo.Metadata;

/// <summary>The <c>Seo</c> configuration section, with its defaults in <c>Configuration/Web.Seo.json</c>.</summary>
public sealed class SeoOptions : IValidatableObject
{
    public const string SectionName = "Seo";

    /// <summary>The public origin, an absolute URL without trailing slash; the only source of absolute URLs.</summary>
    [Required(AllowEmptyStrings = false)]
    public string PublicOrigin { get; set; } = string.Empty;

    [Required(AllowEmptyStrings = false)]
    public string SiteName { get; set; } = "Virtual Economy Index";

    /// <summary>When true, every response is <c>noindex</c>.</summary>
    public bool ForceNoIndex { get; set; }

    [Required(AllowEmptyStrings = false)]
    public string DefaultSocialImagePath { get; set; } = "/images/brand/social-default.png";

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrEmpty(PublicOrigin))
        {
            yield break;
        }

        var isAbsolute = Uri.TryCreate(PublicOrigin, UriKind.Absolute, out var origin)
            && (origin.Scheme == Uri.UriSchemeHttps || origin.Scheme == Uri.UriSchemeHttp);
        if (!isAbsolute || PublicOrigin.EndsWith('/'))
        {
            yield return new ValidationResult(
                "Seo:PublicOrigin must be an absolute HTTP or HTTPS URL without trailing slash.",
                [nameof(PublicOrigin)]);
        }
    }
}
