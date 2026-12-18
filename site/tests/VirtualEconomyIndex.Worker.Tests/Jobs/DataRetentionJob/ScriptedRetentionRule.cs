using VirtualEconomyIndex.Worker.Jobs.DataRetentionJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.DataRetentionJob;

/// <summary>A rule that holds a number of expired rows, or throws; it counts its calls.</summary>
internal sealed class ScriptedRetentionRule(string tableName, int expiredRowCount, bool throws = false, Action? onCall = null) : IRetentionRule
{
    public string TableName { get; } = tableName;

    public int RemainingRowCount { get; private set; } = expiredRowCount;

    public int CallCount { get; private set; }

    public Task<int> DeleteBatchAsync(DateTime nowUtc, int batchSize, CancellationToken cancellationToken)
    {
        CallCount++;
        onCall?.Invoke();
        if (throws)
        {
            throw new InvalidOperationException("The rule failed.");
        }

        var deleted = Math.Min(batchSize, RemainingRowCount);
        RemainingRowCount -= deleted;
        return Task.FromResult(deleted);
    }
}
