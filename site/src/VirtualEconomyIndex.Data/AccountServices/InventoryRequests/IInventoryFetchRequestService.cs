using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Data.AccountServices.InventoryRequests;

/// <summary>Stores requested reads of public Steam inventories and their results (task ACC-036). It never calls Steam itself.</summary>
public interface IInventoryFetchRequestService
{
    /// <summary>
    /// Queues a read of the profile and returns the token of its result. A profile read less than
    /// <see cref="InventoryOptions.CacheMinutes"/> ago returns the token of that read and costs the visitor nothing.
    /// </summary>
    Task<InventoryFetchRequestResult> RequestAsync(string gameSlug, string? profileText, string clientAddressHash, CancellationToken cancellationToken);

    /// <summary>The read behind the token, or null when the token is unknown or expired.</summary>
    Task<InventoryFetchResult?> GetAsync(string resultToken, CancellationToken cancellationToken);

    /// <summary>The newest finished read of the profile younger than <see cref="InventoryOptions.CacheMinutes"/>, or null.</summary>
    Task<IReadOnlyList<InventoryLine>?> FindRecentAsync(string gameSlug, string steamIdentifier, CancellationToken cancellationToken);

    /// <summary>Ends a queued read. The profile name the visitor entered is removed with it.</summary>
    Task CompleteAsync(
        string resultToken,
        InventoryImportStatus status,
        string? steamIdentifier,
        IReadOnlyList<InventoryLine> lines,
        CancellationToken cancellationToken);

    /// <summary>The lines with their items and current reference prices, in the order given.</summary>
    Task<IReadOnlyList<InventoryHoldingReadModel>> ReadHoldingsAsync(string gameSlug, IReadOnlyList<InventoryLine> lines, CancellationToken cancellationToken);
}
