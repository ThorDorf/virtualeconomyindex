using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Stories;

/// <summary>The stories of our short videos, each with the item it is about, and the apps whose viewers are led to them.</summary>
public sealed class StoryOptions
{
    public const string SectionName = "Stories";

    /// <summary>The names of the visit sources (<c>Analytics:Visitors:Sources</c>) whose visitors open the newest story instead of the home page.</summary>
    public List<string> VideoSources { get; set; } = [];

    /// <summary>The days the price line of the story goes back.</summary>
    [Range(7, 3650)]
    public int HistoryDays { get; set; } = 365;

    /// <summary>The stories by the last part of their address.</summary>
    public Dictionary<string, Story> Items { get; } = new(StringComparer.Ordinal);
}

/// <summary>One story. It is shown from the moment its video is out, and only while its item has a price.</summary>
public sealed class Story
{
    /// <summary>When the video is posted, in Coordinated Universal Time.</summary>
    [Required]
    public DateTimeOffset? PublishedAt { get; set; }

    /// <summary>What the viewer remembers, such as "The stolen party hat".</summary>
    [Required]
    public string Title { get; set; } = string.Empty;

    /// <summary>One sentence that leads from the video to the price.</summary>
    [Required]
    public string Lead { get; set; } = string.Empty;

    /// <summary>The address of the item, or of one version of it.</summary>
    [Required]
    public string ItemPath { get; set; } = string.Empty;

    /// <summary>Whether the item is a trading card, which is shown as one.</summary>
    public bool IsCard { get; set; }

    /// <summary>What exactly the price is for.</summary>
    [Required]
    public string PriceNote { get; set; } = string.Empty;

    /// <summary>What the button says when it leads to the page that answers the viewer's own question; without it the button leads to the item.</summary>
    public string? ActionText { get; set; }

    /// <summary>The address of that page. Both are given, or neither.</summary>
    public string? ActionPath { get; set; }

    /// <summary>The addresses of the items to look at next.</summary>
    public List<string> NextItemPaths { get; set; } = [];
}
