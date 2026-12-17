#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Writers;
#pragma warning restore IDE0130

/// <summary>Deletes expired rows of the price tables by date in small batches, so retention needs no partitioning (TECH-3).</summary>
public interface IRetentionDeleter
{
    /// <summary>
    /// Deletes at most <paramref name="batchSize"/> rows of <paramref name="table"/> whose time column is before
    /// <paramref name="cutoffUtc"/>, oldest first, in one short transaction, and returns the number of rows deleted.
    /// A result below <paramref name="batchSize"/> means no expired row is left.
    /// </summary>
    Task<int> DeleteBatchAsync(RetentionTable table, DateTime cutoffUtc, int batchSize, CancellationToken cancellationToken);
}
