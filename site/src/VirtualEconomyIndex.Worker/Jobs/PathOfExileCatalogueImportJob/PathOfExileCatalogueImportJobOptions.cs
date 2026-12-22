using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.PathOfExileCatalogueImportJob;

/// <summary>The settings of <see cref="PathOfExileCatalogueImportJobBase"/> outside its schedule, from the section <c>CatalogueImport:&lt;connector name&gt;</c>; named options by connector name.</summary>
public sealed class PathOfExileCatalogueImportJobOptions : IValidatableObject
{
    /// <summary><c>games.slug</c> of the game.</summary>
    [Required]
    public string GameSlug { get; set; } = string.Empty;

    /// <summary><c>item_classes.class_key</c> of the items in that game.</summary>
    [Required]
    public string ItemClassKey { get; set; } = string.Empty;

    /// <summary><c>marketplaces.slug</c> of the exchange whose items go into <c>marketplace_variant_mappings</c>.</summary>
    [Required]
    public string MarketplaceSlug { get; set; } = string.Empty;

    /// <summary>The items by the identifier of the game, without the leading <c>Metadata/Items/</c>.</summary>
    [MinLength(1)]
    public Dictionary<string, PathOfExileListedItem> Items { get; set; } = [];

    /// <summary>Items written per transaction (at most 1,000, TECH-3).</summary>
    [Range(1, 1000)]
    public int BatchSize { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        Items.Where(entry => string.IsNullOrWhiteSpace(entry.Value.Name) || string.IsNullOrWhiteSpace(entry.Value.Category))
            .Select(entry => new ValidationResult($"The listed item {entry.Key} needs a Name and a Category.", [nameof(Items)]));
}

/// <summary>One item of the list: the name players know it by, and its category on the site.</summary>
public sealed class PathOfExileListedItem
{
    public string Name { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;
}
