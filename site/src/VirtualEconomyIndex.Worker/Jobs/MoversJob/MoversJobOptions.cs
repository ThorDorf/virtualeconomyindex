using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.MoversJob;

/// <summary>The section <c>Movers</c> (architecture section 8, product specification section 3.9).</summary>
public sealed class MoversJobOptions
{
    public const string SectionName = "Movers";

    /// <summary><c>Movers:Windows</c>: the window keys calculated, from <c>24-hours</c>, <c>7-days</c>, <c>30-days</c>.</summary>
    [Required]
    [MinLength(1)]
    public List<string> Windows { get; set; } = [];

    /// <summary><c>Movers:ListSize</c>: rows per game, window and direction (default 50).</summary>
    [Range(1, 1000)]
    public int ListSize { get; set; } = 50;

    /// <summary><c>Movers:MinimumPrice</c>: the lowest reference price of an eligible variant (default 1.00).</summary>
    [Range(typeof(decimal), "0", "1000000")]
    public decimal MinimumPrice { get; set; } = 1.00m;

    /// <summary><c>Movers:MinimumMarketplaces</c>: marketplaces behind the reference price (default 3).</summary>
    [Range(1, 100)]
    public int MinimumMarketplaces { get; set; } = 3;

    /// <summary><c>Movers:MinimumLiquidityScore</c>: the lowest liquidity score of an eligible variant (default 40).</summary>
    [Range(0, 100)]
    public int MinimumLiquidityScore { get; set; } = 40;

    /// <summary>
    /// <c>Movers:MinimumTradedDays:&lt;game slug&gt;</c>: for a game whose exchange publishes its trades, the days with trades an item needs in the last
    /// 30, in place of <see cref="MinimumMarketplaces"/> and <see cref="MinimumLiquidityScore"/>. The offers of a rarely traded item jump by a
    /// thousand percent without any news in it.
    /// </summary>
    public Dictionary<string, int> MinimumTradedDays { get; } = new(StringComparer.Ordinal);

    /// <summary>
    /// <c>Movers:MinimumDailyTradedValue:&lt;game slug&gt;</c>: for the same games, what players must pay for an item on an average day of the last 30,
    /// in the currency of the game. Without it the list leads with items of a few coins.
    /// </summary>
    public Dictionary<string, decimal> MinimumDailyTradedValue { get; } = new(StringComparer.Ordinal);
}
