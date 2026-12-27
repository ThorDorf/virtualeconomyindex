namespace VirtualEconomyIndex.Web.Pages.Account.Watchlist;

/// <summary>What <c>watchlist-account.js</c> sends to keep the list of this browser and that of the account the same.</summary>
/// <param name="Version">The version of the format, 1.</param>
/// <param name="Entries">The watched pages.</param>
/// <param name="Known">The addresses the last answer left in this browser.</param>
/// <param name="KnownQuantities">How many the visitor had of them by that answer, for those with a number.</param>
public sealed record AccountWatchlistRequest(int Version, IReadOnlyList<WatchlistRequestEntry>? Entries, IReadOnlyList<string?>? Known, IReadOnlyDictionary<string, decimal>? KnownQuantities = null);
