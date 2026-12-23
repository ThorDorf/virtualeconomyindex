namespace VirtualEconomyIndex.Web.Components.WatchlistLink;

/// <summary>What the watchlist link prints.</summary>
public sealed record WatchlistLinkViewModel(string Path, bool IsCurrent, int MaximumEntries, string AddressPattern);
