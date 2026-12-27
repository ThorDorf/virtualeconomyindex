namespace VirtualEconomyIndex.Web.Pages.Account.Watchlist;

/// <summary>Starred items on the front page for someone who comes back.</summary>
/// <param name="Heading">Since when the changes are counted.</param>
/// <param name="Items">The items, the largest change first.</param>
public sealed record SinceLastVisitView(string Heading, IReadOnlyList<SinceLastVisitItem> Items);
