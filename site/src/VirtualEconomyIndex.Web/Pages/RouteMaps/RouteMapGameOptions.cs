using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.RouteMaps;

/// <summary>The map of one game.</summary>
public sealed class RouteMapGameOptions
{
    /// <summary>What the game takes from the seller, in percent of the price, without any trading skill.</summary>
    public decimal SaleTaxPercent { get; set; }

    /// <summary>The pieces that must be for sale before a trip is news for the page of the game. 0 where the source does not count them.</summary>
    public int MinimumQuantity { get; set; } = 1;

    /// <summary>
    /// True where a trip sells with an offer of its own at the lowest price of the second market, because the source knows few buy orders.
    /// <see cref="SaleTaxPercent"/> then includes the fee for the offer.
    /// </summary>
    public bool SellsByOffer { get; set; }

    /// <summary>A price more than this many times above or below the reference price is no end of a trip, because one odd offer is no market. 0 counts all.</summary>
    [Range(0, 100)]
    public decimal MaximumPriceRatio { get; set; }

    /// <summary>The days with trades an item needs in the last 30 before its trip is news for the page of the game.</summary>
    [Range(0, 30)]
    public int MinimumTradedDays { get; set; }

    /// <summary>A price a player reported longer ago is drawn fainter and makes no trip on the page of the game.</summary>
    [Range(1, 100000)]
    public int FaintAfterMinutes { get; set; } = 720;

    /// <summary>True to open the page of the game with the best trip instead of the item that rose most.</summary>
    public bool OpensPage { get; set; }

    /// <summary>The currency as printed after a number, such as "ISK".</summary>
    public string Currency { get; set; } = string.Empty;

    /// <summary>The digits after the point in the numbers the script writes. 0 for a currency without parts.</summary>
    [Range(0, 4)]
    public int FractionDigits { get; set; } = 2;

    /// <summary>The size of the drawing. The places of <see cref="Hubs"/> are in its units.</summary>
    public int Width { get; set; }

    public int Height { get; set; }

    /// <summary>The place of every market by the name of its connector.</summary>
    public IReadOnlyDictionary<string, RouteMapPlaceOptions> Hubs { get; set; } = new Dictionary<string, RouteMapPlaceOptions>(StringComparer.Ordinal);
}
