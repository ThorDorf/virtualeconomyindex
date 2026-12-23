using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

/// <summary>The <c>Content:TableShortCodes</c> configuration section (fragment <c>Configuration/Web.ContentTableShortCodes.json</c>).</summary>
public sealed class TableShortCodeOptions
{
    public const string SectionName = "Content:TableShortCodes";

    /// <summary>The game used when the page the table is shown on is not a game page.</summary>
    [Required]
    [MinLength(1)]
    public string GameSlug { get; set; } = "cs2";

    /// <summary>The largest number of rows of any table.</summary>
    [Range(1, 500)]
    public int MaximumRowCount { get; set; } = 50;

    /// <summary>How many days older than the newest case valuation a valuation may be and still be listed.</summary>
    [Range(0, 30)]
    public int MaximumCaseValuationLagDays { get; set; } = 1;

    /// <summary>The page that explains the price after fees.</summary>
    [Required]
    [MinLength(1)]
    public string FeesMethodologyPath { get; set; } = "/methodology/marketplace-fees/";

    /// <summary>
    /// How many marketplaces must have a variant for sale before it can rank as cheapest or most expensive or count in the
    /// StatTrak comparison, by game slug. A game that is not here needs one.
    /// </summary>
    public Dictionary<string, int> MinimumMarketplaceCounts { get; set; } = new(StringComparer.Ordinal);

    /// <summary>The prices, in dollars and in rising order, at which the StatTrak table starts a new row.</summary>
    public IList<decimal> StatTrakPriceSteps { get; } = [];

    /// <summary>The fewest pairs a row of the StatTrak table needs, so that a typical value means something.</summary>
    [Range(1, 1000)]
    public int MinimumStatTrakPairs { get; set; } = 20;

    /// <summary>The lowest price without StatTrak for the list of single StatTrak items; below it a cent moves the percentage.</summary>
    [Range(0, 10000)]
    public decimal MinimumStatTrakListPrice { get; set; } = 5m;

    /// <summary>How much less, in percent, a skin must cost with StatTrak to be listed as cheaper; a smaller gap is chance.</summary>
    [Range(0, 100)]
    public decimal MinimumStatTrakSavingPercent { get; set; } = 5m;

    /// <summary>How the high alchemy table counts, by game slug.</summary>
    public Dictionary<string, HighAlchemyOptions> HighAlchemy { get; set; } = new(StringComparer.Ordinal);

    public int MinimumMarketplaceCount(string gameSlug) => MinimumMarketplaceCounts.GetValueOrDefault(gameSlug, 1);

    /// <summary>What the data sources table says about each marketplace, by connector name.</summary>
    public Dictionary<string, DataSourceDescription> DataSources { get; set; } = new(StringComparer.Ordinal);

    /// <summary>What the game sources table says about each game, by game slug.</summary>
    public Dictionary<string, GameSourceDescription> GameSources { get; set; } = new(StringComparer.Ordinal);
}
