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

    /// <summary>
    /// Well-known items by game slug, which belong to the catalogue also while nobody sells one on Waxpeer: its list holds only what
    /// is for sale at that moment, and an index with such an item would never start.
    /// </summary>
    public Dictionary<string, List<WaxpeerKnownItem>> KnownItems { get; } = new(StringComparer.Ordinal);
}

/// <summary>One item of <see cref="WaxpeerCatalogueImportJobOptions.KnownItems"/>, with the values Waxpeer gives it.</summary>
public sealed class WaxpeerKnownItem
{
    public string MarketHashName { get; set; } = string.Empty;

    public string Type { get; set; } = string.Empty;

    public string ImageUrl { get; set; } = string.Empty;
}
