using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Features.Accounts.MoveEmails;

namespace VirtualEconomyIndex.Web.Pages.Account.Watchlist;

/// <summary>A filled watchlist.</summary>
/// <param name="Stage">The item that moved most in 24 hours while the visitor owns nothing; the empty opening when no address is served any more; null when <paramref name="Totals"/> open the page.</param>
/// <param name="StageItem">The item of <paramref name="Stage"/>, or null.</param>
/// <param name="Totals">What the visitor owns, one stage for each currency.</param>
/// <param name="OwnedTiles">The most valuable owned items.</param>
/// <param name="OwnedRows">The other owned items.</param>
/// <param name="Tiles">The items that are only followed, the largest move first.</param>
/// <param name="Missing">The entries without a page.</param>
public sealed record WatchlistView(
    StageContent? Stage,
    WatchlistTile? StageItem,
    IReadOnlyList<StageContent> Totals,
    IReadOnlyList<WatchlistTile> OwnedTiles,
    IReadOnlyList<WatchlistTile> OwnedRows,
    IReadOnlyList<WatchlistTile> Tiles,
    IReadOnlyList<MissingWatchedItem> Missing)
{
    /// <summary>The emails about the list, or null while there are none to offer.</summary>
    public MoveEmailState? MoveEmails { get; init; }
}
