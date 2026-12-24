using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.GuildWars2;

/// <summary>The settings of <see cref="GuildWars2CatalogueImportJob"/> outside its schedule, from the section <c>CatalogueImport:GuildWars2</c>.</summary>
public sealed class GuildWars2CatalogueImportJobOptions
{
    public const string SectionName = "CatalogueImport:GuildWars2";

    /// <summary><c>games.slug</c> of the game.</summary>
    [Required]
    public string GameSlug { get; set; } = string.Empty;

    /// <summary>The address of the picture of an item, with <c>{0}</c> for what names it at the source; null for none.</summary>
    public string? PictureAddressPattern { get; set; }

    /// <summary><c>item_classes.class_key</c> of the items in that game.</summary>
    [Required]
    public string ItemClassKey { get; set; } = string.Empty;

    /// <summary><c>marketplaces.slug</c> of the trading post.</summary>
    [Required]
    public string MarketplaceSlug { get; set; } = string.Empty;

    /// <summary>Only this many items, those with the highest traded value of the last seven days.</summary>
    [Range(1, 30000)]
    public int MaximumItems { get; set; }

    /// <summary>A shorter item list than this is taken for a broken response: nothing is written.</summary>
    [Range(1, 30000)]
    public int MinimumItems { get; set; }

    /// <summary>Items written per transaction (at most 1,000, TECH-3).</summary>
    [Range(1, 1000)]
    public int BatchSize { get; set; }
}
