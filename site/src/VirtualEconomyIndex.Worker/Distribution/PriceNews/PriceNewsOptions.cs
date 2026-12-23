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

    /// <summary>A game gets this many posts of each type a day, as long as there is something to tell.</summary>
    [Range(1, 24)]
    public int PostsPerTypeAndGamePerDay { get; set; } = 1;

    /// <summary>The largest moves of a game among which the best story is looked for.</summary>
    [Range(1, 50)]
    public int CandidatesPerGame { get; set; } = 12;

    /// <summary>A story about an item that every player knows counts this many times as much as one about another item.</summary>
    [Range(1, 10)]
    public decimal KnownItemWeight { get; set; } = 4m;

    /// <summary>The dearer thing of a question costs at least this many times the cheaper one, so that the answer is clear.</summary>
    [Range(1.01, 100)]
    public decimal MinimumQuestionRatio { get; set; } = 1.2m;

    /// <summary>With a larger difference everyone knows the answer.</summary>
    [Range(1.01, 100)]
    public decimal MaximumQuestionRatio { get; set; } = 4m;

    /// <summary>A thing is only compared with another when it buys at least this many of them.</summary>
    [Range(2, 20)]
    public decimal MinimumSwapRatio { get; set; } = 3m;

    /// <summary>An item gets a post of its own once in this many days.</summary>
    [Range(1, 365)]
    public int DaysBetweenPostsOfAnItem { get; set; } = 14;

    /// <summary>The days in the graph of a single item.</summary>
    [Range(30, 365)]
    public int HistoryDays { get; set; } = 90;

    /// <summary>Fewer daily prices than this make no graph and no post.</summary>
    [Range(10, 365)]
    public int MinimumHistoryPoints { get; set; } = 45;

    /// <summary>The words of an item name that say which drawing shows it, by the name of the drawing without its colour.</summary>
    public Dictionary<string, List<string>> DrawingWords { get; set; } = new(StringComparer.Ordinal);

    /// <summary><c>Distribution:PriceNews:Games:&lt;slug&gt;</c>. A game that is not listed here gets no posts.</summary>
    public Dictionary<string, PriceNewsGameOptions> Games { get; set; } = new(StringComparer.Ordinal);
}

public sealed class PriceNewsGameOptions
{
    /// <summary>The name of the game as the picture shows it.</summary>
    [Required(AllowEmptyStrings = false)]
    public string Name { get; set; } = string.Empty;

    /// <summary>The hashtag of the game, without the sign.</summary>
    [Required(AllowEmptyStrings = false)]
    public string Hashtag { get; set; } = string.Empty;

    /// <summary>The colour of a picture whose item has none of its own.</summary>
    [Required(AllowEmptyStrings = false)]
    public string Colour { get; set; } = "neutral";

    /// <summary>Items that every player knows, with the drawing that shows each. Without them a game gets no questions and swaps.</summary>
    public Dictionary<string, string> KnownItems { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}
