using System.ComponentModel.DataAnnotations;
using VirtualEconomyIndex.Worker.Jobs.RuneScape;

namespace VirtualEconomyIndex.Worker.Jobs.RuneScapeCatalogueImportJob;

/// <summary>The settings of <see cref="RuneScapeCatalogueImportJob"/> outside its schedule, from the section <c>CatalogueImport:&lt;game&gt;</c> of each game in <see cref="RuneScapeGames"/>.</summary>
public sealed class RuneScapeCatalogueImportJobOptions
{
    public const string SectionName = "CatalogueImport";

    /// <summary>The connector whose source lists the items of the game.</summary>
    [Required]
    public string ConnectorName { get; set; } = string.Empty;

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

    /// <summary>Our own pictures by item name (<c>wwwroot/images/drawn/</c>); the source has pictures of the publisher, which we may not show.</summary>
    public Dictionary<string, string> Pictures { get; } = new(StringComparer.Ordinal);
}
