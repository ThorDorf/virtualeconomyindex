namespace VirtualEconomyIndex.Web.Pages.Play.MySteamItems;

/// <summary>One kind of item in the inventory, with all pieces of it.</summary>
/// <param name="Title">What it is called, such as "Redline".</param>
/// <param name="Kind">What it is, such as "AK-47, Field-Tested", or empty.</param>
/// <param name="ImageKey">The key of its picture, or null.</param>
/// <param name="PagePath">The address of its page, or null.</param>
/// <param name="Quantity">How many pieces there are.</param>
/// <param name="Price">Today's price of one.</param>
/// <param name="StartPrice">The price of one at the start of the year, or null.</param>
/// <param name="WatchPath">The address the watchlist keeps for exactly this version, or null.</param>
public sealed record MySteamItemsItem(string Title, string Kind, string? ImageKey, string? PagePath, int Quantity, decimal Price, decimal? StartPrice, string? WatchPath = null)
{
    public decimal Value => Price * Quantity;

    /// <summary>The change of the price since the start of the year in percent, or null.</summary>
    public decimal? ChangePercent => StartPrice is > 0m ? (Price - StartPrice.Value) / StartPrice.Value * 100m : null;
}
