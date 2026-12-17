using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Ingestion.Catalogue.CounterStrike2;

/// <summary>
/// The keys of <c>Connectors:ByMykelCatalogue</c> that <c>ConnectorOptions</c> does not have. Bound from the same
/// section; the shared keys (<c>Enabled</c>, <c>BaseAddress</c>, rate limit, terms) stay in <c>ConnectorOptions</c>.
/// </summary>
public sealed class ByMykelCatalogueOptions
{
    public const string SectionName = "Connectors:ByMykelCatalogue";

    /// <summary>The branch, tag or commit the files are read from (<c>main</c> in the scheduled import).</summary>
    [Required]
    public string GitReference { get; set; } = string.Empty;

    /// <summary>The commit the recorded fixtures were taken from; for documentation and tests, never used to download.</summary>
    public string PinnedCommit { get; set; } = string.Empty;

    /// <summary>The folder below the git reference that holds the English files.</summary>
    [Required]
    public string ApiPath { get; set; } = string.Empty;

    /// <summary>Where the last good copy is kept, relative to the content root unless rooted.</summary>
    [Required]
    public string LastGoodCopyDirectory { get; set; } = string.Empty;

    /// <summary>A download whose record count in any file is smaller than the last good copy's by more than this percentage is rejected.</summary>
    [Range(0, 100)]
    public int MaximumShrinkPercent { get; set; }
}
