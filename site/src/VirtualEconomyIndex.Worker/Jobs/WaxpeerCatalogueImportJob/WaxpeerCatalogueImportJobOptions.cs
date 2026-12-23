using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.WaxpeerCatalogueImportJob;

/// <summary>The settings of <see cref="WaxpeerCatalogueImportJob"/> outside its schedule, from the section <c>CatalogueImport:Waxpeer</c>.</summary>
public sealed class WaxpeerCatalogueImportJobOptions
{
    public const string SectionName = "CatalogueImport:Waxpeer";

    /// <summary>A shorter item list than this is taken for a broken response: nothing is written.</summary>
    [Range(1, 100000)]
    public int MinimumItems { get; set; }

    /// <summary>Items written per transaction (at most 1,000, TECH-3).</summary>
    [Range(1, 1000)]
    public int BatchSize { get; set; }
}
