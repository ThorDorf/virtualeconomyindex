using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.FinalFantasy14;

/// <summary>The settings of the Final Fantasy XIV imports outside their schedules, from the section <c>FinalFantasy14</c>.</summary>
public sealed class FinalFantasy14Options
{
    public const string SectionName = "FinalFantasy14";

    /// <summary><c>games.slug</c> of the game.</summary>
    [Required]
    public string GameSlug { get; set; } = string.Empty;

    /// <summary>The address of the picture of an item, with <c>{0}</c> for what names it at the source; null for none.</summary>
    public string? PictureAddressPattern { get; set; }

    /// <summary><c>item_classes.class_key</c> of the items in that game.</summary>
    [Required]
    public string ItemClassKey { get; set; } = string.Empty;

    /// <summary><c>marketplaces.slug</c> of every data centre whose prices are read.</summary>
    [Required]
    [MinLength(1)]
    public List<string> MarketplaceSlugs { get; } = [];

    /// <summary>A shorter item list than this is taken for a broken response: nothing is written.</summary>
    [Range(1, 100000)]
    public int MinimumItems { get; set; }

    /// <summary>Items written per transaction (at most 1,000, TECH-3).</summary>
    [Range(1, 1000)]
    public int BatchSize { get; set; }

    /// <summary>A step stops reading the item list, and starts no writing, with less time left than this: a batch of items still needs it.</summary>
    [Range(0, 100)]
    public int SecondsKeptForWriting { get; set; }

    /// <summary>The connector of the one data centre whose sales become the price history and the traded value.</summary>
    [Required]
    public string HistoryConnectorName { get; set; } = string.Empty;
}
