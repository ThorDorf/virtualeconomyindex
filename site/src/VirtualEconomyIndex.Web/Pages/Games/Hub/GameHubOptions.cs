using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>The <c>GameHub</c> configuration section (task WEB-017, <c>Web.GameHub.json</c>). Every key has a default here.</summary>
public sealed class GameHubOptions
{
    public const string SectionName = "GameHub";

    /// <summary>The items every player of a game knows, in the order they are shown, by game slug.</summary>
    public Dictionary<string, IReadOnlyList<string>> KnownItemSlugs { get; } = new(StringComparer.Ordinal);

    /// <summary>The number of them on the page: two rows of four on a computer.</summary>
    [Range(1, 24)]
    public int KnownItemCount { get; set; } = 8;

    /// <summary>This many of the most valuable items are read when a game has too few chosen ones.</summary>
    [Range(1, 200)]
    public int KnownItemCandidateCount { get; set; } = 40;

    /// <summary>The labels of ordinary variants that are left out, because they tell a player nothing.</summary>
    public IReadOnlyList<string> OrdinaryVariantLabels { get; set; } = [];

    /// <summary>The number of rises, and of falls.</summary>
    [Range(1, 20)]
    public int MoveItemCount { get; set; } = 5;

    /// <summary>With fewer items that moved, the bar of moving prices is left out.</summary>
    [Range(1, 20)]
    public int TapeMinimumItemCount { get; set; } = 4;

    /// <summary>With fewer rises or falls the two lists are left out.</summary>
    [Range(1, 20)]
    public int MoveMinimumItemCount { get; set; } = 3;

    /// <summary>A larger change comes from a single odd offer, not from the market, so it is not shown.</summary>
    [Range(1, 10000)]
    public decimal MoveMaximumChangePercent { get; set; } = 60;

    /// <summary>The number of categories chosen by picture; the others are named in one list that opens.</summary>
    [Range(1, 200)]
    public int CategoryPictureCount { get; set; } = 24;

    /// <summary>The number of items, by listed value, among which the pictures of the categories are looked for.</summary>
    [Range(1, 1000)]
    public int CategoryPictureCandidateCount { get; set; } = 200;

    /// <summary>The games that have cases and collections, whose start pages link to those two lists.</summary>
    [Required]
    public IReadOnlyList<string> GamesWithCases { get; set; } = ["cs2"];

    /// <summary>The index whose value is a market value in dollars, not points, and that is therefore not shown as an index.</summary>
    [Required]
    public string MarketCapitalisationIndexSlug { get; set; } = "cs2-market-capitalisation";

    /// <summary>The page that names the source of every price.</summary>
    [Required]
    public string SourceMethodologyPath { get; set; } = "/methodology/data-sources/";

    /// <summary>The fewest links that make the row "More prices" worth its place.</summary>
    [Range(1, 20)]
    public int MoreMinimumTileCount { get; set; } = 2;
}
