using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Home.Shell;

/// <summary>The <c>HomeShell</c> configuration section of the home page (WEB-008). Every key has a default here.</summary>
public sealed class HomeShellOptions
{
    public const string SectionName = "HomeShell";

    /// <summary>An item whose highest price is below this many times its lowest draws no line: it would be flat.</summary>
    [Range(1, 2)]
    public decimal LineMinimumRatio { get; set; } = 1.002m;

    /// <summary>The moving bar shows only moves over this window, so that its percentages can be compared.</summary>
    [Required(AllowEmptyStrings = false)]
    public string TapeWindowKey { get; set; } = "7-days";

    /// <summary>A move of an item with a longer name is left out of the moving bar.</summary>
    [Range(5, 200)]
    public int TapeNameMaximumLength { get; set; } = 32;

    /// <summary>The sum of money the page opens with, in United States dollars.</summary>
    [Range(1, 10000)]
    public int BudgetStartAmount { get; set; } = 100;

    /// <summary>The number of items of a game, by listed value, among which those for the sum are chosen.</summary>
    [Range(10, 1000)]
    public int BudgetCandidateCount { get; set; } = 250;

    /// <summary>How many items there are between a price and ten times that price.</summary>
    [Range(1, 10)]
    public int BudgetStepsPerTenfold { get; set; } = 4;

    /// <summary>Items below this price in United States dollars are left out: nobody wonders about thousands of the same thing.</summary>
    [Range(0.01, 100)]
    public decimal BudgetMinimumPrice { get; set; } = 0.3m;

    /// <summary>An item with a longer name is left out: the names stand in narrow columns.</summary>
    [Range(5, 200)]
    public int BudgetNameMaximumLength { get; set; } = 32;
}
