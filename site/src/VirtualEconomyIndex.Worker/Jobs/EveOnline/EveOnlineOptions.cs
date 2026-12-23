using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.EveOnline;

/// <summary>The settings of the EVE Online imports outside their schedules, from the section <c>EveOnline</c>.</summary>
public sealed class EveOnlineOptions
{
    public const string SectionName = "EveOnline";

    /// <summary><c>games.slug</c> of the game.</summary>
    [Required]
    public string GameSlug { get; set; } = string.Empty;

    /// <summary>The address of the picture of an item, with <c>{0}</c> for what names it at the source; null for none.</summary>
    public string? PictureAddressPattern { get; set; }

    /// <summary>The categories whose items have no picture at the source, by name.</summary>
    public IReadOnlyList<string> CategoriesWithoutPictures { get; set; } = [];

    /// <summary><c>item_classes.class_key</c> of the items in that game.</summary>
    [Required]
    public string ItemClassKey { get; set; } = string.Empty;

    /// <summary><c>marketplaces.slug</c> of every trade hub whose prices are read.</summary>
    [Required]
    [MinLength(1)]
    public List<string> MarketplaceSlugs { get; } = [];

    /// <summary>A shorter item list than this is taken for a broken response: nothing is written.</summary>
    [Range(1, 100000)]
    public int MinimumItems { get; set; }

    /// <summary>Items written per transaction (at most 1,000, TECH-3).</summary>
    [Range(1, 1000)]
    public int BatchSize { get; set; }

    /// <summary>A step stops reading the item list, and starts no writing, with less time left than this: names and a batch of items still need it.</summary>
    [Range(0, 100)]
    public int SecondsKeptForWriting { get; set; }

    /// <summary>The shortest time between two batches of history requests. The source allows 300 history requests per minute.</summary>
    [Range(0, 60)]
    public int SecondsPerHistoryBatch { get; set; }

    /// <summary>The connector of the one trade hub whose region gives the price history and the traded value.</summary>
    [Required]
    public string HistoryConnectorName { get; set; } = string.Empty;
}
