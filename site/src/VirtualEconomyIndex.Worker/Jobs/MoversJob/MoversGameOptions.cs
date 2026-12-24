using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.MoversJob;

/// <summary>
/// <c>Movers:Games:{gameSlug}</c>: the filters of a game that differ from the shared ones of the section. A game whose prices come
/// from its own exchange has one marketplace and prices in its own currency (decisions URL-3 and PROD-5). A key left out keeps
/// the shared filter.
/// </summary>
public sealed class MoversGameOptions
{
    /// <summary>The lowest price of an eligible variant, in the currency of the game.</summary>
    [Range(typeof(decimal), "0", "1000000000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    public decimal? MinimumPrice { get; set; }

    [Range(1, 100)]
    public int? MinimumMarketplaces { get; set; }

    [Range(0, 100)]
    public int? MinimumLiquidityScore { get; set; }

    /// <summary>
    /// The lowest value traded in a day, in the currency of the game: a thin market is easy to push. It is the volume of the last 24 hours,
    /// and the average of the last 30 days where <see cref="MinimumTradedDays"/> is set, at the lower price of the two ends of the window. Null for no such filter.
    /// </summary>
    [Range(typeof(decimal), "0", "1000000000000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    public decimal? MinimumDailyTradedValue { get; set; }

    /// <summary>
    /// For a game whose exchange publishes its trades: the days with trades an item needs in the last 30. The offers of a rarely
    /// traded item jump by a thousand percent without any news in it. Null for no such filter.
    /// </summary>
    [Range(1, 31)]
    public int? MinimumTradedDays { get; set; }

    /// <summary>The largest rise that is believed, in percent, and the fall that undoes it (500 and -83.3): a larger one comes from a single odd trade at one end. Null for no such filter.</summary>
    [Range(1, 100_000)]
    public int? MaximumChangePercent { get; set; }

    /// <summary>
    /// For a game with several marketplaces: a move above this limit, in percent, counts only when the cheapest offer has come at least half of the
    /// way up as well, and when it does not merely lead back to the price of the longer window. One marketplace with an odd offer moves
    /// the typical price and nothing else. Zero asks it of every move: with a higher limit the unconfirmed moves just below it fill the
    /// list. Null for no such filter.
    /// </summary>
    [Range(0, 1000)]
    public int? ConfirmedByOffersAbovePercent { get; set; }

    /// <summary>
    /// For a price that one trade can set: how long a move must hold at both ends of its window (<see cref="MoverPriceRanges"/>).
    /// Null for no such filter.
    /// </summary>
    public MoversSteadyPriceOptions? SteadyPrices { get; set; }
}
