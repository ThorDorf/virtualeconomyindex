namespace VirtualEconomyIndex.Web.Pages.PriceHistory;

/// <summary>A game update the prices are compared around.</summary>
public sealed class PriceHistoryUpdateOptions
{
    public string Name { get; set; } = string.Empty;

    public DateOnly Day { get; set; }
}
