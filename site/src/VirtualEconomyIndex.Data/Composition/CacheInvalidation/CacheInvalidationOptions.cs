using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Data.Composition.CacheInvalidation;

/// <summary>The <c>CacheInvalidation</c> configuration section, with its defaults in <c>Configuration/Data.CacheInvalidation.json</c>.</summary>
public sealed class CacheInvalidationOptions
{
    public const string SectionName = "CacheInvalidation";

    /// <summary>When false, the cache invalidation listener is not registered as a step-completed handler.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>The most events read with one query; the listener reads page after page until none are left.</summary>
    [Range(1, 100000)]
    public int MaximumEventsPerCall { get; set; } = 2000;
}
