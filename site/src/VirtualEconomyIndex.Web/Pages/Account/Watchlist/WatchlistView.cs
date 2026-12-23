using VirtualEconomyIndex.Web.Components.Stage;

namespace VirtualEconomyIndex.Web.Pages.Account.Watchlist;

/// <summary>A filled watchlist.</summary>
/// <param name="Stage">The item that moved most in 24 hours; the empty opening when no address is served any more.</param>
/// <param name="StagePath">The watched address of <paramref name="Stage"/>.</param>
/// <param name="StageAlias">The other address of the same thing, or null.</param>
/// <param name="Tiles">The other items, the largest move first.</param>
/// <param name="Missing">The entries without a page.</param>
public sealed record WatchlistView(StageContent Stage, string? StagePath, string? StageAlias, IReadOnlyList<WatchlistTile> Tiles, IReadOnlyList<MissingWatchedItem> Missing);
