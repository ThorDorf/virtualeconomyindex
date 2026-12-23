namespace VirtualEconomyIndex.Web.Pages.Account.Watchlist;

/// <summary>The list as the browser keeps it under the key <c>watchlist</c> and sends it to be filled with prices. The server stores none of it.</summary>
/// <param name="Version">The version of the format, 1.</param>
/// <param name="Entries">The watched pages.</param>
public sealed record WatchlistRequest(int Version, IReadOnlyList<WatchlistRequestEntry>? Entries);
