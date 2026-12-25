using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Distribution.PriceNews;

/// <summary>
/// <c>Distribution:PriceNews</c>: the ideas for posts. A person or Claude found each one in the prices, because a formula finds
/// changes and no surprises. The job fills in the prices of the moment and posts an idea only while it is still true.
/// </summary>
public sealed class PriceNewsOptions
{
    public const string SectionName = "Distribution:PriceNews";

    /// <summary>Older prices are not posted, so nothing goes out while the prices stand still.</summary>
    [Range(1, 72)]
    public int MaximumAgeHours { get; set; } = 6;

    [Range(1, 24)]
    public int PostsPerDay { get; set; } = 4;

    /// <summary>The time between two ideas. The job runs far more often, so that the first one goes out soon after a publish.</summary>
    [Range(1, 1440)]
    public int MinutesBetweenPosts { get; set; } = 180;

    /// <summary>The day starts at this hour, so that the posts meet players in Europe and America awake.</summary>
    [Range(0, 23)]
    public int FirstHourUtc { get; set; } = 11;

    /// <summary>The same idea comes back after this many days at the earliest.</summary>
    [Range(1, 1000)]
    public int DaysBetweenRepeats { get; set; } = 120;

    /// <summary>An idea about a year needs a first price at least this many days old.</summary>
    [Range(1, 366)]
    public int YearDays { get; set; } = 355;

    /// <summary>The words on the link to the item, whose name takes the place of {0}.</summary>
    [Required(AllowEmptyStrings = false)]
    public string LinkTitle { get; set; } = "{0}: price today";

    /// <summary>The games by their slug; ideas may only name items of these.</summary>
    public Dictionary<string, PriceNewsGameOptions> Games { get; set; } = new(StringComparer.Ordinal);

    public List<PriceIdeaOptions> Ideas { get; set; } = [];
}

public sealed class PriceNewsGameOptions
{
    /// <summary>The hashtag of the game, without the sign: one that the feeds for this game collect.</summary>
    [Required(AllowEmptyStrings = false)]
    public string Hashtag { get; set; } = string.Empty;

    /// <summary>Whether the pictures are pixel art, which is at most doubled, so that it stays small and sharp.</summary>
    public bool HasPixelPictures { get; set; }

    /// <summary>An item counts only with at least this many offers; a single strange offer is no price.</summary>
    [Range(0, 10000)]
    public int MinimumOffers { get; set; }
}

public enum PriceIdeaKind
{
    /// <summary>Two items side by side, the first one dearer.</summary>
    SideBySide,

    /// <summary>One item in two states, such as worn and clean, the first one dearer.</summary>
    TwoStates,

    /// <summary>The prices of two items over a year; the first one did better.</summary>
    YearRace,

    /// <summary>One item whose price became many times higher or lower in a year.</summary>
    YearChange,

    /// <summary>One item and its price, large.</summary>
    OneItem,

    /// <summary>The first item beside several small ones with one price for all of them, such as a dinner.</summary>
    Basket,

    /// <summary>The first item beside as many of the second one as its price buys.</summary>
    Heap,

    /// <summary>Three items with a number each that was counted by hand and never changes.</summary>
    Counted,

    /// <summary>What the game itself writes about an item, and its price; two items when their descriptions belong together.</summary>
    Quote,
}

public sealed class PriceIdeaOptions
{
    /// <summary>Never changed once posted: it keeps the idea from being posted twice.</summary>
    [Required(AllowEmptyStrings = false)]
    public string Name { get; set; } = string.Empty;

    public PriceIdeaKind Kind { get; set; }

    /// <summary>The post. {price}, {start}, {other}, {times} and {count} (whole times) become the prices of the moment.</summary>
    [Required(AllowEmptyStrings = false)]
    public string Text { get; set; } = string.Empty;

    /// <summary>What stands in our own reply below the post, such as the end of a story, with the same places for prices as the text.</summary>
    public string Reply { get; set; } = string.Empty;

    /// <summary>The post leads to the page of this one.</summary>
    public PriceIdeaItemOptions First { get; set; } = new();

    public PriceIdeaItemOptions? Second { get; set; }

    /// <summary>The items of a basket, or the second and third of a count.</summary>
    public List<PriceIdeaItemOptions> Others { get; set; } = [];

    /// <summary>The words above a basket, or the small line under a count, such as the day it is about.</summary>
    public string Caption { get; set; } = string.Empty;

    /// <summary>A single item is compared with this amount in the money of its game, such as the price of a new game.</summary>
    [Range(0.01, 1_000_000)]
    public decimal ComparedWith { get; set; } = 1;

    /// <summary>
    /// The idea is true while the first price is between these many times the second one. For a race: the growth of the first
    /// against that of the second. For a change: the price now against that of a year ago.
    /// </summary>
    public decimal MinimumTimes { get; set; } = 1.2m;

    public decimal MaximumTimes { get; set; } = decimal.MaxValue;

    /// <summary>The last day of an idea for an occasion, such as Christmas.</summary>
    public DateOnly? Until { get; set; }

    /// <summary>The ground of the picture, or of its two halves.</summary>
    public List<string> Grounds { get; set; } = [];
}

public sealed class PriceIdeaItemOptions
{
    [Required(AllowEmptyStrings = false)]
    public string Game { get; set; } = string.Empty;

    /// <summary>The exact name on the site; empty when <see cref="DearestContaining"/> is used.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>The dearest item whose name holds these letters, for a post about "any" of a kind.</summary>
    public string DearestContaining { get; set; } = string.Empty;

    /// <summary>The version, such as "Battle-Scarred"; empty for the main one.</summary>
    public string Variant { get; set; } = string.Empty;

    /// <summary>The words above the picture; empty for the name of the item.</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>What the game writes about the item, letter for letter.</summary>
    public string Quote { get; set; } = string.Empty;

    /// <summary>Stands in the picture instead of the price: a counted number, or a question mark.</summary>
    public string Statement { get; set; } = string.Empty;
}
