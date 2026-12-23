using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Home.Shell;

/// <summary>The <c>HomeShell</c> configuration section of the home page (WEB-008). Every key has a default here.</summary>
public sealed class HomeShellOptions
{
    public const string SectionName = "HomeShell";

    /// <summary>The slug of the game whose first tool with an answer stands on the page.</summary>
    [Required(AllowEmptyStrings = false)]
    public string ToolsGameSlug { get; set; } = "cs2";

    /// <summary>The games whose best known item is offered instead of typing.</summary>
    public string[] ExampleGames { get; set; } = ["cs2", "poe", "osrs"];

    /// <summary>The number of items to open instead of typing.</summary>
    [Range(0, 12)]
    public int ExampleCount { get; set; } = 3;

    /// <summary>An example with a longer name is left out: three stand in one line.</summary>
    [Range(5, 100)]
    public int ExampleNameMaximumLength { get; set; } = 24;

    /// <summary>The number of marketplaces of the price comparison.</summary>
    [Range(2, 8)]
    public int OfferCount { get; set; } = 4;

    /// <summary>How many items are looked at until one is for sale in several places.</summary>
    [Range(1, 10)]
    public int ComparedItemAttempts { get; set; } = 3;

    /// <summary>The item of the day is one of this many most expensive top items with a picture; each day takes the next one.</summary>
    [Range(1, 50)]
    public int ItemOfTheDayCandidateCount { get; set; } = 30;

    /// <summary>The item of the day costs at least this many United States dollars, while there is one.</summary>
    [Range(0, 100000)]
    public decimal ItemOfTheDayMinimumPrice { get; set; } = 50m;

    /// <summary>The number of items to guess one after the other, each of another game.</summary>
    [Range(1, 5)]
    public int GuessRoundCount { get; set; } = 3;

    /// <summary>The number of prices to choose from in the guess.</summary>
    [Range(2, 4)]
    public int GuessCount { get; set; } = 3;

    /// <summary>Every price of the guess is this many times the one before.</summary>
    [Range(1.5, 10)]
    public double GuessStep { get; set; } = 2.5;

    /// <summary>The number of moves, each of another game.</summary>
    [Range(0, 8)]
    public int MoveCount { get; set; } = 4;

    /// <summary>A move of an item with a longer name is left out: the names stand in a narrow column.</summary>
    [Range(5, 200)]
    public int MoveNameMaximumLength { get; set; } = 32;
}
