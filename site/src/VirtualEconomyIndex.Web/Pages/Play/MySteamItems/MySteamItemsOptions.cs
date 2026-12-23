using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Play.MySteamItems;

/// <summary>The <c>MySteamItems</c> configuration section.</summary>
public sealed class MySteamItemsOptions
{
    public const string SectionName = "MySteamItems";

    /// <summary>The switch of the whole page. While it is false the page answers 404.</summary>
    public const string EnabledKey = "Features:MySteamItems";

    /// <summary>Whether search engines may list the page and the site links to it. While it is false only who knows the address finds it.</summary>
    public bool IsListed { get; set; }

    /// <summary>The games whose inventories are read, one request each, in this order. Each needs an entry in <c>SteamInventory:Games</c>.</summary>
    [MinLength(1)]
    public IList<string> GameSlugs { get; init; } = [];

    /// <summary>The games whose pictures are photographs with their own background; they get round corners.</summary>
    public IList<string> FramedGameSlugs { get; init; } = [];

    /// <summary>How long a result stays in memory. It is never written to disk or to the database.</summary>
    [Range(15, 1440)]
    public int KeepMinutes { get; set; } = 60;

    /// <summary>The oldest result makes room for a new one.</summary>
    [Range(1, 10000)]
    public int MaximumKeptResults { get; set; } = 500;

    /// <summary>Seconds after which a visitor asks again while the inventory of another one is being read.</summary>
    [Range(1, 60)]
    public int BusyWaitSeconds { get; set; } = 4;

    /// <summary>Items in the picture.</summary>
    [Range(1, 9)]
    public int MaximumPictures { get; set; } = 9;

    /// <summary>Items below the picture.</summary>
    [Range(1, 200)]
    public int MaximumListedItems { get; set; } = 48;

    /// <summary>The price at the start of the year is the middle close of this many days from 1 January.</summary>
    [Range(1, 31)]
    public int StartDays { get; set; } = 7;

    /// <summary>The change of the year is shown in percent when items worth at least this share of the total had a price in January.</summary>
    [Range(1, 100)]
    public int MinimumComparedPercent { get; set; } = 40;

    /// <summary>From this share on the change is shown in dollars: nearly everything was compared, so the amount is true for the whole inventory.</summary>
    [Range(1, 100)]
    public int MinimumPercentForAmount { get; set; } = 90;

    /// <summary>An item that cost less in January is never the best keep: a cent more is no rise worth telling.</summary>
    [Range(0.01, 1000)]
    public decimal MinimumBestKeepPrice { get; set; } = 1m;

    /// <summary>A larger rise is more likely a wrong price than a good keep.</summary>
    [Range(1, 100000)]
    public decimal MaximumBestKeepPercent { get; set; } = 1000m;

    /// <summary>The items of the picture on the page before somebody enters a profile.</summary>
    public IList<MySteamItemsExampleItem> ExampleItems { get; init; } = [];
}

/// <summary>One item of the example.</summary>
public sealed class MySteamItemsExampleItem
{
    [Required]
    public string GameSlug { get; set; } = string.Empty;

    /// <summary>The market name.</summary>
    [Required]
    public string Name { get; set; } = string.Empty;

    [Range(1, 100000)]
    public int Quantity { get; set; } = 1;
}
