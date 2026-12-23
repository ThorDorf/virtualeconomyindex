namespace VirtualEconomyIndex.Web.Features.TradeUnits;

/// <summary>Counts a price in the item that the players of the page's game pay with.</summary>
public interface ITradeUnit
{
    /// <summary>The price in that item, such as "5.1 keys", or null when the game has none, it has no price, or the price is too small.</summary>
    Task<string?> CountAsync(decimal? amount, CancellationToken cancellationToken);
}
