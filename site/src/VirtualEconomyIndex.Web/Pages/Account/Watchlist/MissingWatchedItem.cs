namespace VirtualEconomyIndex.Web.Pages.Account.Watchlist;

/// <summary>A watched address that has no page any more.</summary>
/// <param name="Path">The watched address, to take it off the list.</param>
/// <param name="Name">What the item was called, as far as its address still tells.</param>
public sealed record MissingWatchedItem(string Path, string Name);
