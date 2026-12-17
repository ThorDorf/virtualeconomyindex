using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Seo.Caching.Policies;

/// <summary>One entry of <c>Caching:Policies:&lt;Name&gt;</c>; all values are seconds from 0 to 86400.</summary>
public sealed class CachePolicyOptions
{
    public const int MaximumSeconds = 86400;

    /// <summary>How long the in-process output cache keeps the response; 0 switches caching off for the policy.</summary>
    [Range(0, MaximumSeconds)]
    public int DurationSeconds { get; set; }

    /// <summary><c>s-maxage</c> of the <c>Cache-Control</c> header (sent by SEO-009).</summary>
    [Range(0, MaximumSeconds)]
    public int SharedMaximumAgeSeconds { get; set; }

    /// <summary><c>max-age</c> of the <c>Cache-Control</c> header (sent by SEO-009).</summary>
    [Range(0, MaximumSeconds)]
    public int BrowserMaximumAgeSeconds { get; set; }

    /// <summary><c>stale-while-revalidate</c> of the <c>Cache-Control</c> header; 0 omits it (sent by SEO-009).</summary>
    [Range(0, MaximumSeconds)]
    public int StaleWhileRevalidateSeconds { get; set; }
}
