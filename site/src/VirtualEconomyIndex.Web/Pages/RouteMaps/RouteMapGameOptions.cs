namespace VirtualEconomyIndex.Web.Pages.RouteMaps;

/// <summary>The map of one game.</summary>
public sealed class RouteMapGameOptions
{
    /// <summary>What the game takes from the seller, in percent of the price, without any trading skill.</summary>
    public decimal SaleTaxPercent { get; set; }

    /// <summary>The pieces that must be for sale before a trip is news for the page of the game.</summary>
    public int MinimumQuantity { get; set; } = 1;

    /// <summary>The currency as printed after a number, such as "ISK".</summary>
    public string Currency { get; set; } = string.Empty;

    /// <summary>The size of the drawing. The places of <see cref="Hubs"/> are in its units.</summary>
    public int Width { get; set; }

    public int Height { get; set; }

    /// <summary>The place of every market by the name of its connector.</summary>
    public IReadOnlyDictionary<string, RouteMapPlaceOptions> Hubs { get; set; } = new Dictionary<string, RouteMapPlaceOptions>(StringComparer.Ordinal);
}
