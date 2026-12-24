using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.IndexNowSubmissionJob;

/// <summary>
/// The section <c>IndexNow</c> as the submission job reads it (architecture section 8, search playbook section 4.8). The key is
/// public by design (the site serves it at <c>/&lt;key&gt;.txt</c>), so it stands in the fragment; it is never written into a log.
/// </summary>
public sealed class IndexNowSubmissionJobOptions : IValidatableObject
{
    public const string SectionName = "IndexNow";

    /// <summary>The name of the <see cref="System.Net.Http.HttpClient"/> the job asks the factory for.</summary>
    public const string HttpClientName = "IndexNow";

    /// <summary><c>IndexNow:Enabled</c>: the switch; false means the job sends nothing.</summary>
    public bool Enabled { get; set; }

    /// <summary><c>IndexNow:Key</c>: the secret key, 32 hexadecimal characters; empty means the job sends nothing.</summary>
    public string Key { get; set; } = string.Empty;

    /// <summary><c>IndexNow:Endpoint</c>: the IndexNow service address. It must never be a Google endpoint (search playbook section 4.8 rule 5).</summary>
    [Required(AllowEmptyStrings = false)]
    public string Endpoint { get; set; } = "https://api.indexnow.org/indexnow";

    /// <summary><c>IndexNow:Host</c>: the public host name of the site, used in <c>host</c>, <c>keyLocation</c> and every submitted URL.</summary>
    [Required(AllowEmptyStrings = false)]
    public string Host { get; set; } = "virtualeconomyindex.com";

    /// <summary>
    /// The database of the live site. Pages are announced only from it, so that a local run or a test of a finished build never
    /// submits its own pages in the name of the live site.
    /// </summary>
    [Required(AllowEmptyStrings = false)]
    public string LiveDatabaseName { get; set; } = "virtualeconomyindex_com_db";

    /// <summary><c>IndexNow:MaximumUrlsPerRequest</c>: the most URLs one request carries (the protocol allows 10,000).</summary>
    [Range(1, 10000)]
    public int MaximumUrlsPerRequest { get; set; } = 10000;

    /// <summary><c>IndexNow:RequestTimeoutSeconds</c>: how long one request may take (rule 11: no number is a constant in code).</summary>
    [Range(1, 300)]
    public int RequestTimeoutSeconds { get; set; } = 30;

    /// <summary>True when the endpoint is an absolute HTTPS address whose host is not a Google host.</summary>
    public static bool IsAllowedEndpoint(string? endpoint)
    {
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var address) || address.Scheme != Uri.UriSchemeHttps)
        {
            return false;
        }

        var host = address.Host;
        return !(host.Equals("google.com", StringComparison.OrdinalIgnoreCase)
            || host.EndsWith(".google.com", StringComparison.OrdinalIgnoreCase)
            || host.EndsWith(".googleapis.com", StringComparison.OrdinalIgnoreCase)
            || host.Equals("googleapis.com", StringComparison.OrdinalIgnoreCase));
    }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!IsAllowedEndpoint(Endpoint))
        {
            yield return new ValidationResult(
                "IndexNow:Endpoint must be an absolute HTTPS address and never a Google endpoint.",
                [nameof(Endpoint)]);
        }
    }
}
