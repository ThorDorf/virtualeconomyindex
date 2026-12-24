using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.AlbionOnline;

/// <summary>The settings of the Albion Online item list outside its schedule, from the section <c>AlbionOnline</c>.</summary>
public sealed class AlbionOnlineOptions
{
    public const string SectionName = "AlbionOnline";

    /// <summary><c>games.slug</c> of the game.</summary>
    [Required]
    public string GameSlug { get; set; } = string.Empty;

    /// <summary>The address of the picture of an item, with <c>{0}</c> for what names it at the source; null for none.</summary>
    public string? PictureAddressPattern { get; set; }

    /// <summary><c>item_classes.class_key</c> of the items in that game.</summary>
    [Required]
    public string ItemClassKey { get; set; } = string.Empty;

    /// <summary><c>marketplaces.slug</c> of every city whose prices are read.</summary>
    [Required]
    [MinLength(1)]
    public List<string> MarketplaceSlugs { get; } = [];

    /// <summary>Items written per transaction (at most 1,000, TECH-3).</summary>
    [Range(1, 1000)]
    public int BatchSize { get; set; }
}
