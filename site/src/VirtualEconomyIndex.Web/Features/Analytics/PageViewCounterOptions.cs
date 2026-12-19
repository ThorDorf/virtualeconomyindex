using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Features.Analytics;

/// <summary>The <c>Analytics:PageViewCounter</c> configuration section, with its values in <c>Configuration/Web.Analytics.json</c>.</summary>
public sealed class PageViewCounterOptions
{
    public const string SectionName = "Analytics:PageViewCounter";

    /// <summary>When false, nothing of the counter is registered.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>How many seconds pass between two flushes of the in-memory counts to <c>visit_counters</c>.</summary>
    [Range(1, int.MaxValue)]
    public int FlushIntervalSeconds { get; set; } = 60;

    /// <summary>A request whose path starts with one of these prefixes is not counted.</summary>
    public List<string> ExcludedPathPrefixes { get; set; } = [];
}
