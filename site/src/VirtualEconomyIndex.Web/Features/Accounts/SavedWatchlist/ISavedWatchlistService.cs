namespace VirtualEconomyIndex.Web.Features.Accounts.SavedWatchlist;

/// <summary>The watchlist of an account, which the browsers of its owner keep the same.</summary>
public interface ISavedWatchlistService
{
    /// <summary>
    /// Brings the list of a browser and that of the account together and returns the result. What the browser had after the last
    /// time and has no more was removed there; what it has and did not have then is new. Anything else is as the account says,
    /// so an item removed on another device leaves this browser as well.
    /// </summary>
    /// <param name="userIdentifier">The account.</param>
    /// <param name="entries">The list of the browser.</param>
    /// <param name="knownPaths">The list as the last call for this account left it in the browser; empty the first time.</param>
    /// <param name="knownQuantities">How many there were of them then. A number that the browser changed since wins, any other is as the account says.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The list for the browser, or null when the account no longer exists.</returns>
    Task<IReadOnlyList<SavedWatchlistEntry>?> MergeAsync(
        long userIdentifier,
        IReadOnlyList<SavedWatchlistEntry> entries,
        IReadOnlyList<string> knownPaths,
        IReadOnlyDictionary<string, decimal> knownQuantities,
        CancellationToken cancellationToken);

    /// <summary>The list of the account, oldest entry first.</summary>
    Task<IReadOnlyList<SavedWatchlistEntry>> ListAsync(long userIdentifier, CancellationToken cancellationToken);
}
