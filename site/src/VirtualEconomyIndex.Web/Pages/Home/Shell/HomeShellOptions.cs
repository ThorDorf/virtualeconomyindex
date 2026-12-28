using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Home.Shell;

/// <summary>The <c>HomeShell</c> configuration section of the home page (WEB-008).</summary>
public sealed class HomeShellOptions
{
    public const string SectionName = "HomeShell";

    /// <summary>Which picture of its set stands on the tile of a game, counted from 0 at the heaviest item; the first when a game is not named.</summary>
    public Dictionary<string, int> TilePicturePositions { get; } = new(StringComparer.Ordinal);

    /// <summary>The items every player knows, as "game/item", in their order on the page.</summary>
    public List<string> FamousItems { get; } = [];

    /// <summary>The number of moves in each direction.</summary>
    [Range(1, 32)]
    public int MoveCount { get; set; } = 8;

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

    /// <summary>The games whose ways to make money stand on the page.</summary>
    public List<string> MoneyGames { get; } = [];

    /// <summary>The number of ways of each of these games.</summary>
    [Range(1, 10)]
    public int MoneyCount { get; set; } = 3;
}
