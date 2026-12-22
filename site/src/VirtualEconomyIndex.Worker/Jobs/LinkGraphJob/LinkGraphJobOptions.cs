using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.LinkGraphJob;

/// <summary>The section <c>LinkGraph</c> as <see cref="LinkGraphJob"/> reads it (architecture section 8).</summary>
public sealed class LinkGraphJobOptions : IValidatableObject
{
    public const string SectionName = "LinkGraph";

    /// <summary>The name of the <see cref="System.Net.Http.HttpClient"/> of the crawl.</summary>
    public const string HttpClientName = "LinkGraph";

    /// <summary><c>LinkGraph:BaseAddress</c>: the only address the crawl sends requests to. Only its scheme, host and port are used.</summary>
    [Required(AllowEmptyStrings = false)]
    public string BaseAddress { get; set; } = "https://virtualeconomyindex.com";

    /// <summary><c>LinkGraph:PublicHost</c>: the <c>Host</c> header of every request, and the host whose absolute links are internal.</summary>
    [Required(AllowEmptyStrings = false)]
    public string PublicHost { get; set; } = "virtualeconomyindex.com";

    /// <summary><c>LinkGraph:RequestsPerSecond</c>: the token bucket of the crawl (default 10).</summary>
    [Range(1, 1000)]
    public int RequestsPerSecond { get; set; } = 10;

    /// <summary><c>LinkGraph:RequestTimeoutSeconds</c>: how long one page may take before its request counts as failed (default 10).</summary>
    [Range(1, 60)]
    public int RequestTimeoutSeconds { get; set; } = 10;

    /// <summary><c>LinkGraph:MinimumInboundLinks</c>: an <c>Indexable</c> page with fewer inbound links is reported (default 5).</summary>
    [Range(0, 1000)]
    public int MinimumInboundLinks { get; set; } = 5;

    /// <summary><c>LinkGraph:MaximumClickDepth</c>: an <c>Indexable</c> page further from the home page is reported (default 3).</summary>
    [Range(1, 100)]
    public int MaximumClickDepth { get; set; } = 3;

    /// <summary><c>LinkGraph:MaximumFailedRequestPercent</c>: above this share of failed requests the previous graph is kept (default 1).</summary>
    [Range(0, 100)]
    public int MaximumFailedRequestPercent { get; set; } = 1;

    /// <summary><c>LinkGraph:CrawlBatchSize</c>: pages crawled between two writes of the links found (default 50).</summary>
    [Range(1, 1000)]
    public int CrawlBatchSize { get; set; } = 50;

    /// <summary><c>LinkGraph:WriteBatchSize</c>: rows per insert statement and pages per set-based statement (default 1000, TECH-3).</summary>
    [Range(1, 1000)]
    public int WriteBatchSize { get; set; } = 1000;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!Uri.TryCreate(BaseAddress, UriKind.Absolute, out var address)
            || (address.Scheme != Uri.UriSchemeHttps && address.Scheme != Uri.UriSchemeHttp))
        {
            yield return new ValidationResult("LinkGraph:BaseAddress must be an absolute HTTP or HTTPS address.", [nameof(BaseAddress)]);
        }
    }
}
