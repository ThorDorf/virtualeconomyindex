using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>The <c>GameHub</c> configuration section (task WEB-017). Every key has a default here.</summary>
public sealed class GameHubOptions
{
    public const string SectionName = "GameHub";

    /// <summary>The game the header entry "Items" and the footer categories belong to.</summary>
    [Required]
    public string HeaderGameSlug { get; set; } = "cs2";

    /// <summary>The games that have cases and collections, whose hubs link to those two lists.</summary>
    [Required]
    public IReadOnlyList<string> GamesWithCases { get; set; } = ["cs2"];

    /// <summary>
    /// The index whose value is a market value in dollars, not points. The hub shows it as the market capitalisation
    /// tile, so it gets no index tile and is never the index of the chart.
    /// </summary>
    [Required]
    public string MarketCapitalisationIndexSlug { get; set; } = "cs2-market-capitalisation";

    /// <summary>The number of items under "Up most this week" on the hub of a game without an index.</summary>
    [Range(1, 24)]
    public int RisingItemCount { get; set; } = 9;

    /// <summary>The lowest price of those items, so that a move of one cent is not the news of the week.</summary>
    [Range(0, 1000)]
    public int RisingItemMinimumPrice { get; set; } = 1;

    /// <summary>The methodology page of the market capitalisation tile.</summary>
    [Required]
    public string MarketCapitalisationMethodologyPath { get; set; } = "/methodology/market-capitalisation/";

    /// <summary>The methodology page of the index tiles, and of the chart when the index has no page of its own.</summary>
    [Required]
    public string IndexMethodologyPath { get; set; } = "/methodology/index-rules/";
}
