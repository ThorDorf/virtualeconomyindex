using System.ComponentModel.DataAnnotations;
using VirtualEconomyIndex.Domain.Calculators.PlayerExchange;

namespace VirtualEconomyIndex.Web.Pages.Items.PlayerExchange;

/// <summary>The <c>PlayerExchange</c> configuration section: the games in which players trade with each other on one exchange.</summary>
public sealed class PlayerExchangeOptions
{
    public const string SectionName = "PlayerExchange";

    /// <summary>By game slug. A game not named has no such section.</summary>
    public Dictionary<string, PlayerExchangeGame> Games { get; } = new(StringComparer.Ordinal);

    /// <summary>Two prices further apart than this share of the higher one are no market, so no profit is promised.</summary>
    [Range(1.0, 100.0)]
    public decimal MaximumFlipSharePercent { get; set; } = 25m;

    /// <summary>High Level Alchemy is named when it gives at least this share of the price.</summary>
    [Range(1.0, 100.0)]
    public decimal MinimumAlchemySharePercent { get; set; } = 60m;

    /// <summary>How many pieces the slider reaches where the game knows no buy limit.</summary>
    [Range(2, 100000)]
    public int MaximumPieces { get; set; } = 100;

    /// <summary>The currencies a price is also given in, in the games with a currency ladder.</summary>
    public IList<string> WorthInCurrencies { get; } = [];
}

/// <summary>The exchange of one game.</summary>
public sealed class PlayerExchangeGame
{
    [Range(0.0, 100.0)]
    public decimal TaxPercent { get; set; }

    [Range(0.0, 1000000.0)]
    public decimal TaxStartPrice { get; set; }

    public decimal? MaximumTax { get; set; }

    /// <summary>True when the game takes whole coins only.</summary>
    public bool IsTaxRoundedDown { get; set; }

    /// <summary>What it costs to place an order, for the buyer and for the seller.</summary>
    [Range(0.0, 100.0)]
    public decimal OrderFeePercent { get; set; }

    /// <summary>The slugs of the items that are sold without tax.</summary>
    public IList<string> UntaxedItems { get; } = [];

    /// <summary>How many pieces the slider reaches; a buy limit of the item comes first.</summary>
    [Range(2, 100000)]
    public int? MaximumPieces { get; set; }

    public PlayerExchangeTax TaxOf(string itemSlug) =>
        UntaxedItems.Contains(itemSlug) ? new PlayerExchangeTax(0m, OrderFeePercent: OrderFeePercent) : new PlayerExchangeTax(TaxPercent, TaxStartPrice, MaximumTax, IsTaxRoundedDown, OrderFeePercent);
}
