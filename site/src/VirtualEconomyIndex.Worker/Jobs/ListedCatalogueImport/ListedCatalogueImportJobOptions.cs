using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.ListedCatalogueImport;

/// <summary>The settings of <see cref="ListedCatalogueImportJobBase{TAttributes}"/> outside its schedule, from the section <c>CatalogueImport:&lt;connector name&gt;</c>; named options by connector name.</summary>
public sealed class ListedCatalogueImportJobOptions : IValidatableObject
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

    /// <summary>The items by the identifier of the game.</summary>
    [MinLength(1)]
    public Dictionary<string, ListedCatalogueItem> Items { get; set; } = [];

    /// <summary>The address in front of <see cref="ListedCatalogueItem.Picture"/>; empty for a game without pictures.</summary>
    public string PictureBaseAddress { get; set; } = string.Empty;

    /// <summary>Items written per transaction (at most 1,000, TECH-3).</summary>
    [Range(1, 1000)]
    public int BatchSize { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        Items.Where(entry => string.IsNullOrWhiteSpace(entry.Value.Name) || string.IsNullOrWhiteSpace(entry.Value.Category))
            .Select(entry => new ValidationResult($"The listed item {entry.Key} needs a Name and a Category.", [nameof(Items)]));
}

/// <summary>One item of the list: the name players know it by, and its category on the site.</summary>
public sealed class ListedCatalogueItem
{
    public string Name { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    /// <summary>The picture of the item in the game, after <see cref="ListedCatalogueImportJobOptions.PictureBaseAddress"/>; null for none.</summary>
    public string? Picture { get; set; }
}
