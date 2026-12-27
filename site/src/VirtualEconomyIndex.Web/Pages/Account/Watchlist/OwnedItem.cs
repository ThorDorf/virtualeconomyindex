using VirtualEconomyIndex.Data.Queries.Pricing;

namespace VirtualEconomyIndex.Web.Pages.Account.Watchlist;

/// <summary>An item of the list that the visitor has.</summary>
/// <param name="Item">The item with its price.</param>
/// <param name="Quantity">How many.</param>
public sealed record OwnedItem(WatchedItemReadModel Item, decimal Quantity)
{
    /// <summary>What all pieces are worth, or null without a price.</summary>
    public decimal? Value => Item.Price * Quantity;
}
