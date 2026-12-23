#pragma warning disable IDE0130 // Convention 1: the namespace is the project name plus the area folder only.
namespace VirtualEconomyIndex.Data.Writers;

/// <summary>
/// Reads and upserts the latest state per variant and marketplace (<c>marketplace_listing_summaries</c>, data model
/// section 2.2), the table every "now" price comes from.
/// </summary>
public interface IMarketplaceListingSummaryWriter
{
    /// <summary>The current price and quantity of every variant of the game stored for the marketplace, in one <c>SELECT</c>.</summary>
    Task<IReadOnlyDictionary<int, ListingSummaryState>> GetCurrentStatesAsync(short marketplaceIdentifier, short gameIdentifier, CancellationToken cancellationToken);

    /// <summary>
    /// Upserts the rows in multi-row statements of at most <c>Data:BulkInsertRowsPerStatement</c> rows inside one transaction.
    /// Every row gets <c>last_seen_at_utc = seenAtUtc</c>; rows with <see cref="ListingSummaryRow.HasChanged"/> also get the
    /// new values and <c>last_changed_at_utc = seenAtUtc</c>. Returns the number of rows processed.
    /// </summary>
    Task<int> UpsertAsync(short marketplaceIdentifier, IReadOnlyCollection<ListingSummaryRow> rows, DateTime seenAtUtc, CancellationToken cancellationToken);
}
