#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>Reads the items on a visitor's watchlist, which the browser keeps as page addresses.</summary>
public interface IWatchedItemsQuery
{
    /// <summary>
    /// Returns one entry per request whose page is served, in the order of the requests. An address that belongs to no item, case
    /// or version, or to a hidden page, is left out. Not cached: every visitor has another list.
    /// </summary>
    /// <param name="requests">The watched addresses.</param>
    /// <param name="historyDays">The days of daily closes each entry carries.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    Task<IReadOnlyList<WatchedItemReadModel>> GetAsync(IReadOnlyList<WatchedItemRequest> requests, int historyDays, CancellationToken cancellationToken);
}
