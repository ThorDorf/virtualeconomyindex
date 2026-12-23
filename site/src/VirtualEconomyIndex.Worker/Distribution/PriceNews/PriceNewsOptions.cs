using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Distribution.PriceNews;

/// <summary><c>Distribution:PriceNews</c>: which price moves are worth a post.</summary>
public sealed class PriceNewsOptions
{
    public const string SectionName = "Distribution:PriceNews";

    /// <summary>A smaller move is no news.</summary>
    [Range(0.1, 1000)]
    public decimal MinimumChangePercent { get; set; } = 3m;

    /// <summary>A larger move is more often a fault in the data than news, so it is left out.</summary>
    [Range(1, 10000)]
    public decimal MaximumChangePercent { get; set; } = 60m;

    /// <summary>Older lists are not posted, so nothing goes out while the prices stand still.</summary>
    [Range(1, 72)]
    public int MaximumAgeHours { get; set; } = 6;

    /// <summary>The moves shown in each direction.</summary>
    [Range(1, 4)]
    public int MovesPerDirection { get; set; } = 3;

    /// <summary>An item gets a post of its own once in this many days.</summary>
    [Range(1, 365)]
    public int DaysBetweenPostsOfAnItem { get; set; } = 14;

    /// <summary>The days in the graph of a single item.</summary>
    [Range(30, 365)]
    public int HistoryDays { get; set; } = 90;

    /// <summary>Fewer daily prices than this make no graph and no post.</summary>
    [Range(10, 365)]
    public int MinimumHistoryPoints { get; set; } = 45;

    /// <summary><c>Distribution:PriceNews:Games:&lt;slug&gt;</c>. A game that is not listed here gets no posts.</summary>
    public Dictionary<string, PriceNewsGameOptions> Games { get; set; } = new(StringComparer.Ordinal);
}

public sealed class PriceNewsGameOptions
{
    /// <summary>The hashtag of the game, without the sign.</summary>
    [Required(AllowEmptyStrings = false)]
    public string Hashtag { get; set; } = string.Empty;

    /// <summary>The background of the picture, a dark colour.</summary>
    [Required, RegularExpression("^#[0-9a-f]{6}$")]
    public string StageColour { get; set; } = "#1d1d1f";

    /// <summary>The area under the graph, a little lighter.</summary>
    [Required, RegularExpression("^#[0-9a-f]{6}$")]
    public string GroundColour { get; set; } = "#2c2c2e";
}
