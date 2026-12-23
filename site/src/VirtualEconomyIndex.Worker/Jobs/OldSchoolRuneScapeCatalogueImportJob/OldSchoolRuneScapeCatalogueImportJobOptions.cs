using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.OldSchoolRuneScapeCatalogueImportJob;

/// <summary>The settings of <see cref="OldSchoolRuneScapeCatalogueImportJob"/> outside its schedule, from the section <c>CatalogueImport:OldSchoolRuneScape</c>.</summary>
public sealed class OldSchoolRuneScapeCatalogueImportJobOptions
{
    public const string SectionName = "CatalogueImport:OldSchoolRuneScape";

    /// <summary><c>games.slug</c> of the game.</summary>
    [Required]
    public string GameSlug { get; set; } = string.Empty;

    /// <summary><c>item_classes.class_key</c> of the items in that game.</summary>
    [Required]
    public string ItemClassKey { get; set; } = string.Empty;

    /// <summary><c>marketplaces.slug</c> of the exchange whose item identifiers go into <c>marketplace_variant_mappings</c>.</summary>
    [Required]
    public string MarketplaceSlug { get; set; } = string.Empty;

    /// <summary>A shorter item list than this is taken for a broken response: nothing is written.</summary>
    [Range(1, 100000)]
    public int MinimumItems { get; set; }

    /// <summary>Items written per transaction (at most 1,000, TECH-3).</summary>
    [Range(1, 1000)]
    public int BatchSize { get; set; }
}
