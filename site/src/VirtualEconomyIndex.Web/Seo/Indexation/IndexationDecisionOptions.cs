using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Seo.Indexation;

/// <summary>
/// The thresholds of the weekly indexation check (search playbook sections 2.5 and 2.6), bound from <c>IndexationGate</c>.
/// The Web host does not load the worker's fragment, so <c>Web.SeoIndexation.json</c> holds all six defaults.
/// </summary>
public sealed class IndexationDecisionOptions
{
    public const string SectionName = "IndexationGate";

    /// <summary>The indexed share, in percent, that the next cohort needs (decision SEO-2).</summary>
    [Range(0, 100)]
    public int RequiredIndexedPercent { get; set; }

    /// <summary>The cohort age, in days, before the next cohort may open.</summary>
    [Range(0, 3650)]
    public int MinimumCohortAgeDays { get; set; }

    /// <summary>The largest "Crawled - currently not indexed" share, in percent, that still lets the next cohort open.</summary>
    [Range(0, 100)]
    public int MaximumCrawledNotIndexedPercent { get; set; }

    /// <summary>An indexed share below this percent at <see cref="StallAfterDays"/> is a stall.</summary>
    [Range(0, 100)]
    public int StallIndexedPercent { get; set; }

    /// <summary>A "Crawled - currently not indexed" share above this percent at any check is a stall.</summary>
    [Range(0, 100)]
    public int StallCrawledNotIndexedPercent { get; set; }

    /// <summary>The cohort age, in days, from which a low indexed share is a stall.</summary>
    [Range(0, 3650)]
    public int StallAfterDays { get; set; }
}
