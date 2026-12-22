using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Seo.LaunchChecklist;

/// <summary>The <c>Seo:LaunchChecklist</c> configuration section.</summary>
public sealed class LaunchChecklistOptions
{
    public const string SectionName = "Seo:LaunchChecklist";

    /// <summary>URLs requested from each sitemap file.</summary>
    [Range(1, 10000)]
    public int SitemapSampleSize { get; set; } = 50;

    [Range(1, 600)]
    public int RequestTimeoutSeconds { get; set; } = 30;

    /// <summary>The origin limits page requests per minute, so an answer of 429 is waited for and asked again.</summary>
    [Range(0, 20)]
    public int MaximumRetriesAfterTooManyRequests { get; set; } = 3;

    /// <summary>The longest wait before such a retry, and the wait when the answer names none.</summary>
    [Range(0, 600)]
    public int MaximumRetryDelaySeconds { get; set; } = 60;
}
