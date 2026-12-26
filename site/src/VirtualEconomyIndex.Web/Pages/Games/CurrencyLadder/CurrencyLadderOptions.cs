using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Games.CurrencyLadder;

/// <summary>The <c>CurrencyLadder</c> configuration section: which currencies of a game stand on its ladder.</summary>
public sealed class CurrencyLadderOptions
{
    public const string SectionName = "CurrencyLadder";

    /// <summary>The number of priced items read to find the rungs; more than any game with a ladder has.</summary>
    [Range(1, 1000)]
    public int ItemReadCount { get; set; } = 1000;

    /// <summary>With fewer rungs than this there is no ladder.</summary>
    [Range(2, 40)]
    public int MinimumRungCount { get; set; } = 5;

    /// <summary>By game slug. A game not named has no ladder.</summary>
    public Dictionary<string, CurrencyLadderGame> Games { get; } = new(StringComparer.Ordinal);
}

public sealed class CurrencyLadderGame
{
    /// <summary>The currency the prices are in. It has no page, and its value is 1.</summary>
    [Required]
    public string Unit { get; set; } = string.Empty;

    /// <summary>The picture of <see cref="Unit"/>, which is not in the catalogue because it has no price of its own.</summary>
    public string? UnitPicture { get; set; }

    /// <summary>The category whose list opens with the currency exchange.</summary>
    [Required]
    public string CategoryPath { get; set; } = "currency";

    /// <summary>The currency the most valuable one is compared with at first.</summary>
    [Required]
    public string ComparedWith { get; set; } = string.Empty;

    /// <summary>The plural of every currency on the ladder, by its name; the order comes from the prices.</summary>
    public Dictionary<string, string> Plurals { get; } = new(StringComparer.Ordinal);
}
