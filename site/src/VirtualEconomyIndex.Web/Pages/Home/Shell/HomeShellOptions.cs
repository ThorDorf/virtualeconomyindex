using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Home.Shell;

/// <summary>The <c>HomeShell</c> configuration section of the home page (WEB-008).</summary>
public sealed class HomeShellOptions
{
    public const string SectionName = "HomeShell";

    /// <summary>Which picture of its set stands on the tile of a game, counted from 0 at the heaviest item; the first when a game is not named.</summary>
    public Dictionary<string, int> TilePicturePositions { get; } = new(StringComparer.Ordinal);

    /// <summary>The page the "Analyze" tile of the front page opens: the charts of one well-known item.</summary>
    [Required]
    public string AnalyzePath { get; set; } = "/cs2/items/awp-dragon-lore/analytics/";

    /// <summary>The page the "Live" tile of the front page opens.</summary>
    [Required]
    public string LivePath { get; set; } = "/osrs/live/";

    /// <summary>The page the "Indexes" tile of the front page opens.</summary>
    [Required]
    public string IndexesPath { get; set; } = "/indexes/";

    /// <summary>The page the "Where to buy" tile of the front page opens.</summary>
    [Required]
    public string MarketplacesPath { get; set; } = "/marketplaces/";

    /// <summary>The game whose largest price difference shows that marketplaces ask different prices.</summary>
    [Required]
    public string PayLessGame { get; set; } = "cs2";

    /// <summary>The game whose best flip of the day is shown.</summary>
    [Required]
    public string FlipGame { get; set; } = "osrs";

    /// <summary>The number of flips that are read; the first is shown.</summary>
    [Range(2, 20)]
    public int FlipRowCount { get; set; } = 3;

    /// <summary>The game whose "what if you had bought it" is shown.</summary>
    [Required]
    public string WhatIfGame { get; set; } = "dota2";

    /// <summary>Which picture of the set of <see cref="PayLessGame"/> stands for the Steam items, counted from 0.</summary>
    [Range(0, 20)]
    public int SteamItemsPicturePosition { get; set; } = 3;

    /// <summary>The number of moves in each direction.</summary>
    [Range(1, 32)]
    public int MoveCount { get; set; } = 6;

    /// <summary>A move of an item below this price in United States dollars is left out.</summary>
    [Range(0, 1000)]
    public decimal MoveMinimumPrice { get; set; } = 5m;

    /// <summary>In a game with its own currency only the items that this share of the moves is worth less than count, by the value of their offers.</summary>
    [Range(0, 1)]
    public decimal MoveMinimumRank { get; set; } = 0.5m;

    /// <summary>A larger move is more often an odd offer than news, in percent.</summary>
    [Range(10, 10000)]
    public decimal MoveMaximumChangePercent { get; set; } = 700m;

    /// <summary>Lists calculated longer ago, in hours, are not of this week.</summary>
    [Range(1, 200)]
    public int MoveMaximumAgeHours { get; set; } = 48;
}
