namespace VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob;

/// <summary>Cuts the planned items into batches of <c>CatalogueImport:BatchSize</c> and runs them until the deadline.</summary>
public static class CatalogueImportBatches
{
    /// <summary>
    /// Runs <paramref name="writeBatchAsync"/> for every batch from <see cref="CatalogueImportContext.FirstBatchIndex"/>,
    /// starting no batch that would end after <see cref="CatalogueImportContext.DeadlineUtc"/> if it took as long as the longest
    /// one so far (at least one is always written).
    /// </summary>
    /// <returns>Null when the last batch was written; otherwise the index of the next batch.</returns>
    public static async Task<int?> RunAsync<T>(
        IReadOnlyList<T> entries,
        int batchSize,
        CatalogueImportContext importContext,
        TimeProvider timeProvider,
        Func<IReadOnlyList<T>, Task> writeBatchAsync)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(importContext);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(writeBatchAsync);
        ArgumentOutOfRangeException.ThrowIfLessThan(batchSize, 1);

        var batchCount = (entries.Count + batchSize - 1) / batchSize;
        var longestBatch = TimeSpan.Zero;
        for (var batchIndex = importContext.FirstBatchIndex; batchIndex < batchCount; batchIndex++)
        {
            if (batchIndex > importContext.FirstBatchIndex && timeProvider.GetUtcNow().UtcDateTime + longestBatch >= importContext.DeadlineUtc)
            {
                return batchIndex;
            }

            var batch = entries.Skip(batchIndex * batchSize).Take(batchSize).ToList();
            var startedAt = timeProvider.GetTimestamp();
            await writeBatchAsync(batch);
            longestBatch = TimeSpan.FromTicks(Math.Max(longestBatch.Ticks, timeProvider.GetElapsedTime(startedAt).Ticks));
        }

        return null;
    }
}
