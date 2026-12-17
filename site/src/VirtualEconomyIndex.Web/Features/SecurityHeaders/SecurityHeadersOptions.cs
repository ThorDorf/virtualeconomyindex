using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Features.SecurityHeaders;

/// <summary>
/// The <c>Security</c> configuration section (architecture sections 3.8 and 8), with its defaults in
/// <c>Configuration/Web.SecurityHeaders.json</c>.
/// </summary>
public sealed class SecurityHeadersOptions
{
    public const string SectionName = "Security";

    /// <summary>The switch that adds <see cref="ContentSecurityPolicySourcesOptions"/>' additional sources (decision MON-4).</summary>
    public const string AdvertisingEnabledKey = "Advertising:Enabled";

    /// <summary>Value of <c>Strict-Transport-Security</c>, sent only over HTTPS.</summary>
    [Required(AllowEmptyStrings = false)]
    public string StrictTransportSecurity { get; set; } = string.Empty;

    /// <summary>Value of <c>X-Content-Type-Options</c>.</summary>
    [Required(AllowEmptyStrings = false)]
    public string ContentTypeOptions { get; set; } = string.Empty;

    /// <summary>Value of <c>Referrer-Policy</c>.</summary>
    [Required(AllowEmptyStrings = false)]
    public string ReferrerPolicy { get; set; } = string.Empty;

    /// <summary>Value of <c>Permissions-Policy</c>.</summary>
    [Required(AllowEmptyStrings = false)]
    public string PermissionsPolicy { get; set; } = string.Empty;

    /// <summary>Image hosts added to <c>img-src</c>: the Steam image hosts.</summary>
    public IList<string> ImageSources { get; } = [];

    /// <summary>The <c>Security:ContentSecurityPolicy</c> section.</summary>
    public ContentSecurityPolicySourcesOptions ContentSecurityPolicy { get; } = new();
}
