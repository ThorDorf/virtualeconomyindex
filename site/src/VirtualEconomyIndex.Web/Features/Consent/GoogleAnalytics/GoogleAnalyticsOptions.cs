using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Features.Consent.GoogleAnalytics;

/// <summary>The <c>Analytics:GoogleAnalytics*</c> keys, with their values in <c>Configuration/Web.GoogleAnalytics.json</c>.</summary>
public sealed class GoogleAnalyticsOptions : IValidatableObject
{
    public const string SectionName = "Analytics";

    /// <summary>The key of <see cref="GoogleAnalyticsEnabled"/>, also read by the content security policy.</summary>
    public const string EnabledKey = "Analytics:GoogleAnalyticsEnabled";

    public bool GoogleAnalyticsEnabled { get; set; }

    /// <summary>The public identifier of the web stream, for example <c>G-ABCDEF1234</c>.</summary>
    [RegularExpression("^G-[A-Z0-9]+$")]
    public string? GoogleAnalyticsMeasurementIdentifier { get; set; }

    /// <summary>The tag loads only on this host, so a local or test site never adds visits.</summary>
    public string? GoogleAnalyticsHostName { get; set; }

    /// <summary>Pages whose path starts with one of these prefixes never load the tag (monetisation plan section 4.3).</summary>
    public List<string> GoogleAnalyticsExcludedPathPrefixes { get; } = [];

    public bool AppliesTo(PathString path) => GoogleAnalyticsEnabled && !path.StartsWithAny(GoogleAnalyticsExcludedPathPrefixes);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (GoogleAnalyticsEnabled && string.IsNullOrEmpty(GoogleAnalyticsMeasurementIdentifier))
        {
            yield return new ValidationResult($"{EnabledKey} needs {nameof(GoogleAnalyticsMeasurementIdentifier)}.");
        }

        if (GoogleAnalyticsEnabled && string.IsNullOrEmpty(GoogleAnalyticsHostName))
        {
            yield return new ValidationResult($"{EnabledKey} needs {nameof(GoogleAnalyticsHostName)}.");
        }
    }
}
