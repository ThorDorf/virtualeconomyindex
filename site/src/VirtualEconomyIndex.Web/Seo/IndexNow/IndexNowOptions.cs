using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace VirtualEconomyIndex.Web.Seo.IndexNow;

/// <summary>The <c>IndexNow</c> configuration section, with its defaults in <c>Configuration/Web.SeoIndexNow.json</c>. The key and the switch are in <c>Configuration/Worker.IndexNowSubmissionJob.json</c>, shared with the job; the key is public by design.</summary>
public sealed partial class IndexNowOptions : IValidatableObject
{
    public const string SectionName = "IndexNow";

    public bool Enabled { get; set; }

    /// <summary>Thirty-two lower-case hexadecimal characters; required when <see cref="Enabled"/> is true.</summary>
    public string Key { get; set; } = string.Empty;

    [Required(AllowEmptyStrings = false)]
    public string EndpointAddress { get; set; } = "https://api.indexnow.org/indexnow";

    [Range(1, 10000)]
    public int MaximumUrlsPerRequest { get; set; } = 10000;

    public static bool IsValidKey(string? key) => key is not null && KeyPattern().IsMatch(key);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Enabled && !IsValidKey(Key))
        {
            yield return new ValidationResult(
                "IndexNow:Key must be 32 lower-case hexadecimal characters when IndexNow:Enabled is true.",
                [nameof(Key)]);
        }

        if (!Uri.TryCreate(EndpointAddress, UriKind.Absolute, out var endpoint) || endpoint.Scheme != Uri.UriSchemeHttps)
        {
            yield return new ValidationResult(
                "IndexNow:EndpointAddress must be an absolute HTTPS URL.",
                [nameof(EndpointAddress)]);
        }
    }

    [GeneratedRegex("^[0-9a-f]{32}$", RegexOptions.CultureInvariant)]
    private static partial Regex KeyPattern();
}
