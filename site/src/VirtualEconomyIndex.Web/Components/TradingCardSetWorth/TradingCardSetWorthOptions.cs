using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Components.TradingCardSetWorth;

/// <summary>What the cards of a set cost together, on the page of the set.</summary>
public sealed class TradingCardSetWorthOptions
{
    public const string SectionName = "TradingCardSetWorth";

    /// <summary>A set with fewer cards than this gets no total.</summary>
    [Range(2, 200)]
    public int MinimumCardCount { get; set; } = 5;

    /// <summary>The items read of a set or of the booster boxes; more than there are.</summary>
    [Range(1, 200)]
    public int ReadCount { get; set; } = 200;

    /// <summary>The path of the category with the booster boxes of a game, by the slug of the game.</summary>
    public Dictionary<string, string> BoosterBoxCategories { get; } = new(StringComparer.Ordinal);
}
