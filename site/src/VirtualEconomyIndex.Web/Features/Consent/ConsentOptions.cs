using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Features.Consent;

/// <summary>The <c>Consent</c> configuration section, with its values in <c>Configuration/Web.Consent.json</c>.</summary>
public sealed class ConsentOptions
{
    public const string SectionName = "Consent";

    /// <summary>Shows the cookie choice, and the "Cookie settings" button in the footer.</summary>
    public bool Enabled { get; set; }

    /// <summary>Raise it when the text or the purposes change: every visitor is then asked again.</summary>
    [Range(1, int.MaxValue)]
    public int BannerVersion { get; set; } = 1;

    /// <summary>After how many days a visitor is asked again.</summary>
    [Range(1, 365)]
    public int MaximumAgeDays { get; set; } = 365;

    /// <summary>Pages whose path starts with one of these prefixes do not show the choice.</summary>
    public List<string> ExcludedPathPrefixes { get; } = [];

    public bool AppliesTo(PathString path) => Enabled && !path.StartsWithAny(ExcludedPathPrefixes);
}
