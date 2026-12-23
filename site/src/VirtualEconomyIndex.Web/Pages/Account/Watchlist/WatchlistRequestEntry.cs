namespace VirtualEconomyIndex.Web.Pages.Account.Watchlist;

/// <summary>One watched page.</summary>
/// <param name="Path">Its address, see <see cref="WatchedAddress"/>.</param>
/// <param name="AddedAt">When the visitor pressed the star.</param>
public sealed record WatchlistRequestEntry(string? Path, DateTimeOffset AddedAt);
