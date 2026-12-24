using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Items.Worth;

/// <summary>Settings of "One … is worth" (<c>ItemWorth</c>).</summary>
public sealed class ItemWorthOptions
{
    public const string SectionName = "ItemWorth";

    /// <summary>How many items of each game are read, those with the highest listed value first.</summary>
    [Range(10, 1000)]
    public int CandidateCount { get; set; } = 250;

    /// <summary>The same for a game with a currency of its own, which finds its matches among its own items only.</summary>
    [Range(10, 2000)]
    public int OwnCurrencyCandidateCount { get; set; } = 800;

    /// <summary>How far a whole number of the other item may be from the price, in percent.</summary>
    [Range(0.1, 20)]
    public decimal MaximumDifferencePercent { get; set; } = 5m;

    /// <summary>The largest number of pieces that is still easy to picture; a larger one is only taken when nothing else fits. A smaller part than one of so many is never shown.</summary>
    [Range(1, 1000)]
    public int EasyPieceCount { get; set; } = 25;

    /// <summary>More pieces than this say nothing to anyone.</summary>
    [Range(1, 1000000)]
    public int MaximumPieceCount { get; set; } = 5000;

    [Range(1, 6)]
    public int ShownCount { get; set; } = 3;

    [Range(5, 200)]
    public int NameMaximumLength { get; set; } = 28;

    /// <summary>In dollars: below it an item is not known well enough to compare with.</summary>
    [Range(0, 100)]
    public decimal MinimumPrice { get; set; } = 0.3m;

    /// <summary>After this many minutes the prices are read again, in the background.</summary>
    [Range(1, 1440)]
    public int RefreshMinutes { get; set; } = 30;

    /// <summary>Games that already tell what an item is worth in their own currencies.</summary>
    public IReadOnlyList<string> GamesLeftOut { get; set; } = [];
}
