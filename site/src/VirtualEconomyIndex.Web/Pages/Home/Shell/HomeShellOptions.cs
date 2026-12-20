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
}
