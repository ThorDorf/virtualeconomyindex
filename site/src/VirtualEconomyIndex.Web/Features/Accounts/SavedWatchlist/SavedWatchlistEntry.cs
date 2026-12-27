namespace VirtualEconomyIndex.Web.Features.Accounts.SavedWatchlist;

/// <summary>One watched page, in the format that the browser keeps under the key <c>watchlist</c>.</summary>
/// <param name="Path">The address of the item, version or case page.</param>
/// <param name="AddedAt">When the star was pressed.</param>
/// <param name="Quantity">How many the visitor has, or null for an item that is only followed.</param>
public sealed record SavedWatchlistEntry(string Path, DateTimeOffset AddedAt, decimal? Quantity = null);
