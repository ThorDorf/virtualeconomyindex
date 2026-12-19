using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;

/// <summary>The key of the section <c>Caching</c> that <see cref="ReferencePriceJob"/> reads (architecture sections 3.4 and 8).</summary>
public sealed class ReferencePriceJobCachingOptions
{
    public const string SectionName = "Caching";

    /// <summary>
    /// <c>Caching:MaximumItemTagsPerRun</c>: when the price of at most this many items changed in a run, one <c>item:</c> tag per
    /// item is written; otherwise one <c>prices:</c> tag per game (default 500).
    /// </summary>
    [Range(0, 100000)]
    public int MaximumItemTagsPerRun { get; set; } = 500;
}
