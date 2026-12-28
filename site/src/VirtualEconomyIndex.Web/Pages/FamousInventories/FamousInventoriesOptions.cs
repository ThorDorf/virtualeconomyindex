using System.ComponentModel.DataAnnotations;
using VirtualEconomyIndex.Web.Components.Stage;

namespace VirtualEconomyIndex.Web.Pages.FamousInventories;

/// <summary>The <c>FamousInventories</c> configuration section.</summary>
public sealed class FamousInventoriesOptions
{
    public const string SectionName = "FamousInventories";

    [Required(AllowEmptyStrings = false)]
    public string GameSlug { get; set; } = "cs2";

    /// <summary>Whether the inventories are read again from Steam. While it is false the ones that came with the version stay.</summary>
    public bool RefreshEnabled { get; set; }

    /// <summary>An inventory is read again when its last read is older than this.</summary>
    [Range(1, 720)]
    public int RefreshHours { get; set; } = 24;

    /// <summary>The time between two reads. Visitors of "My Steam items" need the same limit of Steam, so it is generous.</summary>
    [Range(1, 1440)]
    public int MinutesBetweenReads { get; set; } = 10;

    /// <summary>How long the counted values are kept.</summary>
    [Range(1, 1440)]
    public int CacheMinutes { get; set; } = 15;

    /// <summary>A larger change of one item in a day is more likely a wrong price than news about a person, and is not counted.</summary>
    [Range(1, 1000)]
    public decimal MaximumDayChangePercent { get; set; } = 40m;

    /// <summary>The change of a day is shown when items worth at least this share of the total have one.</summary>
    [Range(1, 100)]
    public decimal MinimumKnownPercent { get; set; } = 50m;

    /// <summary>The graph is shown when items worth at least this share of the total have a price on its first day.</summary>
    [Range(1, 100)]
    public decimal MinimumGraphPercent { get; set; } = 50m;

    /// <summary>The days that the graph shows at most.</summary>
    [Range(7, 365)]
    public int GraphDays { get; set; } = 90;

    /// <summary>Fewer days than this are no graph. The graph itself draws no shorter line, so less would leave a heading above nothing.</summary>
    [Range(PeriodChange.MinimumDays, 90)]
    public int MinimumGraphDays { get; set; } = PeriodChange.MinimumDays;

    /// <summary>Items on the page of a person, the most valuable first.</summary>
    [Range(1, 200)]
    public int MaximumListedItems { get; set; } = 48;

    /// <summary>The categories of things that are held or worn; the dearest of them is the picture of a person.</summary>
    public IList<string> SkinCategories { get; init; } = [];

    /// <summary>Only people who are publicly known and whose inventory is public. Who asks to be taken off is removed here.</summary>
    public IList<FamousPerson> People { get; init; } = [];
}

/// <summary>A person whose inventory is counted.</summary>
public sealed class FamousPerson
{
    [Required(AllowEmptyStrings = false)]
    public string Slug { get; set; } = string.Empty;

    /// <summary>The name the person plays under. Never the name in a passport.</summary>
    [Required(AllowEmptyStrings = false)]
    public string Name { get; set; } = string.Empty;

    /// <summary>What the person is known for; the key of its text.</summary>
    public FamousPersonKind Kind { get; set; }

    [Required, RegularExpression("^7656119[0-9]{10}$")]
    public string SteamIdentifier { get; set; } = string.Empty;
}

public enum FamousPersonKind
{
    ProfessionalPlayer,
    Streamer,
}
