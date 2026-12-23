namespace VirtualEconomyIndex.Web.Features.Accounts.SavedWatchlist;

/// <summary>One watched page, in the format that the browser keeps under the key <c>watchlist</c>.</summary>
/// <param name="Path">The address of the item, version or case page.</param>
/// <param name="AddedAt">When the star was pressed.</param>
public sealed record SavedWatchlistEntry(string Path, DateTimeOffset AddedAt);
