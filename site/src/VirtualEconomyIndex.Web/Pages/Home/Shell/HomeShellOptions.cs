using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Home.Shell;

/// <summary>The <c>HomeShell</c> configuration section of the home page (WEB-008). Every key has a default here.</summary>
public sealed class HomeShellOptions
{
    public const string SectionName = "HomeShell";

    /// <summary>The slug of the game whose tools the "Tools" section lists.</summary>
    [Required(AllowEmptyStrings = false)]
    public string ToolsGameSlug { get; set; } = "cs2";

    /// <summary>The number of tool links of the "Tools" section.</summary>
    [Range(1, 24)]
    public int ToolLinkCount { get; set; } = 6;

    /// <summary>The number of articles of the "Latest articles" section.</summary>
    [Range(1, 12)]
    public int LatestArticleCount { get; set; } = 3;

    /// <summary>The item of the day is one of this many most expensive top items with a picture; each day takes the next one.</summary>
    [Range(1, 50)]
    public int ItemOfTheDayCandidateCount { get; set; } = 30;

    /// <summary>The item of the day costs at least this many United States dollars, while there is one.</summary>
    [Range(0, 100000)]
    public decimal ItemOfTheDayMinimumPrice { get; set; } = 50m;

    /// <summary>The number of days the line of the item of the day shows.</summary>
    [Range(2, 365)]
    public int ItemOfTheDayHistoryDays { get; set; } = 90;

    /// <summary>The number of item cards of "The most valuable items".</summary>
    [Range(0, 24)]
    public int ValuableItemCount { get; set; } = 6;

    /// <summary>The number of item cards of each movers section.</summary>
    [Range(0, 5)]
    public int MoverCount { get; set; } = 4;
}
